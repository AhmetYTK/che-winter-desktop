package main

import (
	"crypto/ed25519"
	"crypto/sha256"
	"encoding/hex"
	"encoding/json"
	"errors"
	"io"
	"net/url"
	"os"
	"path/filepath"
	"strconv"
	"strings"
	"time"
)

const releaseVersion = "0.11.0"
const maxInstaller = 64 << 20

const releases = "https://github.com/AhmetYTK/che-winter-releases/releases/"
const feedURL = releases + "latest/download/manifest.json"

var publisherKey string // pinned at build time using -X main.publisherKey

func installerURL(v string) string { return releases + "download/v" + v + "/che-Winter-Setup.exe" }

func copyVerified(dst io.Writer, src io.Reader, m releaseManifest) error {
	hash := sha256.New()
	n, e := io.Copy(io.MultiWriter(dst, hash), io.LimitReader(src, m.Size+1))
	if e != nil {
		return e
	}
	if n != m.Size || !strings.EqualFold(hex.EncodeToString(hash.Sum(nil)), m.SHA256) {
		return errors.New("installer integrity check failed")
	}
	return nil
}

type signedManifest struct {
	Payload   []byte `json:"payload"`
	Signature []byte `json:"signature"`
}
type releaseManifest struct {
	Version string `json:"version"`
	URL     string `json:"url"`
	SHA256  string `json:"sha256"`
	Size    int64  `json:"size"`
}

func version(s string) ([3]int, error) {
	var a [3]int
	parts := strings.Split(s, ".")
	if len(parts) != 3 {
		return a, errors.New("invalid release version")
	}
	for i, v := range parts {
		n, e := strconv.Atoi(v)
		if e != nil || n < 0 || n > 9999 || strconv.Itoa(n) != v {
			return a, errors.New("invalid release version")
		}
		a[i] = n
	}
	return a, nil
}
func newer(a, b string) bool {
	x, e := version(a)
	y, f := version(b)
	if e != nil || f != nil {
		return false
	}
	for i := range x {
		if x[i] != y[i] {
			return x[i] > y[i]
		}
	}
	return false
}
func httpsOnly(s string) bool {
	u, e := url.Parse(s)
	return e == nil && u.Scheme == "https" && u.User == nil && (u.Host == "github.com" || u.Host == "release-assets.githubusercontent.com" || u.Host == "objects.githubusercontent.com")
}
func verifyManifest(raw []byte, key ed25519.PublicKey) (releaseManifest, error) {
	var envelope signedManifest
	var m releaseManifest
	if e := json.Unmarshal(raw, &envelope); e != nil {
		return m, e
	}
	if len(key) != ed25519.PublicKeySize || !ed25519.Verify(key, envelope.Payload, envelope.Signature) {
		return m, errors.New("release signature invalid")
	}
	if e := json.Unmarshal(envelope.Payload, &m); e != nil {
		return m, e
	}
	if _, e := version(m.Version); e != nil {
		return m, e
	}
	hash, e := hex.DecodeString(m.SHA256)
	if e != nil || len(hash) != sha256.Size || m.Size <= 0 || m.Size > maxInstaller || m.URL != installerURL(m.Version) {
		return m, errors.New("invalid release metadata")
	}
	return m, nil
}

func updateAllowed(root string) bool {
	b, e := os.ReadFile(filepath.Join(root, "settings.ini"))
	if e != nil {
		return os.IsNotExist(e)
	}
	for _, line := range strings.Split(string(b), "\n") {
		if strings.TrimSpace(line) == "autoUpdate=0" {
			return false
		}
	}
	return true
}

func recentCheck(stamp string, now time.Time) bool {
	last, err := time.Parse(time.RFC3339, stamp)
	return err == nil && !now.Before(last) && now.Sub(last) < 24*time.Hour
}
