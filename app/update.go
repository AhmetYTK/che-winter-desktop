package main

import (
	"crypto/ed25519"
	"encoding/base64"
	"errors"
	"fmt"
	"io"
	"net/http"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"syscall"
	"time"
	"unsafe"
)

func online() bool {
	var flags uint32
	r, _, _ := syscall.NewLazyDLL("wininet.dll").NewProc("InternetGetConnectedState").Call(uintptr(unsafe.Pointer(&flags)), 0)
	return r != 0
}
func updateClient() *http.Client {
	return &http.Client{Timeout: 90 * time.Second, CheckRedirect: func(req *http.Request, via []*http.Request) error {
		if len(via) >= 5 || !httpsOnly(req.URL.String()) {
			return errors.New("unsafe redirect")
		}
		return nil
	}}
}
func get(c *http.Client, u string) (*http.Response, error) {
	if !httpsOnly(u) {
		return nil, errors.New("HTTPS required")
	}
	req, e := http.NewRequest(http.MethodGet, u, nil)
	if e != nil {
		return nil, e
	}
	req.Header.Set("User-Agent", "ChatGPTWinter/"+releaseVersion)
	r, e := c.Do(req)
	if e != nil {
		return nil, e
	}
	if r.StatusCode != 200 {
		r.Body.Close()
		return nil, fmt.Errorf("HTTP %d", r.StatusCode)
	}
	return r, nil
}
func checkUpdate(root string) error {
	if !updateAllowed(root) {
		return nil
	}
	if publisherKey == "" {
		return nil
	}
	key, e := base64.StdEncoding.DecodeString(publisherKey)
	if e != nil || len(key) != ed25519.PublicKeySize {
		return errors.New("invalid embedded publisher key")
	}
	// One worker across all app instances; no traffic when offline or a check was attempted within 24h.
	k := syscall.NewLazyDLL("kernel32.dll")
	name, _ := syscall.UTF16PtrFromString(`Local\ChatGPTWinterUpdateCheck_v1`)
	h, _, last := k.NewProc("CreateMutexW").Call(0, 1, uintptr(unsafe.Pointer(name)))
	if h == 0 {
		return last
	}
	defer k.NewProc("CloseHandle").Call(h)
	if last == syscall.Errno(183) {
		return nil
	}
	defer k.NewProc("ReleaseMutex").Call(h)
	dir := filepath.Join(root, "updates")
	if e = os.MkdirAll(dir, 0700); e != nil {
		return e
	}
	entries, _ := os.ReadDir(dir)
	for _, entry := range entries {
		if strings.HasPrefix(entry.Name(), "setup-") && strings.HasSuffix(entry.Name(), ".exe") {
			if info, err := entry.Info(); err == nil && info.Mode().IsRegular() && time.Since(info.ModTime()) > 24*time.Hour {
				os.Remove(filepath.Join(dir, entry.Name()))
			}
		}
	}
	state := filepath.Join(root, "last-update-check.txt")
	if b, e := os.ReadFile(state); e == nil {
		if recentCheck(string(b), time.Now()) {
			return nil
		}
	}
	if !online() {
		return nil
	}
	if e = os.MkdirAll(root, 0700); e != nil {
		return e
	}
	if e = os.WriteFile(state, []byte(time.Now().UTC().Format(time.RFC3339)), 0600); e != nil {
		return e
	}
	client := updateClient()
	resp, e := get(client, feedURL)
	if e != nil {
		return e
	}
	raw, e := io.ReadAll(io.LimitReader(resp.Body, 65537))
	resp.Body.Close()
	if e != nil {
		return e
	}
	if len(raw) > 65536 {
		return errors.New("manifest too large")
	}
	m, e := verifyManifest(raw, ed25519.PublicKey(key))
	if e != nil {
		return e
	}
	if !newer(m.Version, releaseVersion) {
		return nil
	}
	resp, e = get(client, m.URL)
	if e != nil {
		return e
	}
	defer resp.Body.Close()
	if resp.ContentLength >= 0 && resp.ContentLength != m.Size {
		return errors.New("installer size mismatch")
	}
	f, e := os.CreateTemp(dir, "setup-*.exe")
	if e != nil {
		return e
	}
	file := f.Name()
	keep := false

	defer func() {
		f.Close()
		if !keep {
			os.Remove(file)
		}
	}()
	if e = copyVerified(f, resp.Body, m); e != nil {
		return e
	}
	if e = f.Close(); e != nil {
		return e
	}
	if !updateAllowed(root) {
		return nil
	}
	cmd := exec.Command(file, "/auto-update", m.Version)
	cmd.SysProcAttr = &syscall.SysProcAttr{HideWindow: true, CreationFlags: 0x08000000}
	if e = cmd.Start(); e != nil {
		return e
	}
	keep = true
	return cmd.Process.Release()
}
