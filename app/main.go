package main

import (
	"crypto/sha256"
	_ "embed"
	"fmt"
	"os"
	"os/exec"
	"path/filepath"
	"runtime"
	"syscall"
	"unsafe"
)

//go:embed overlay.exe
var overlay []byte

func message(s string) {
	title, _ := syscall.UTF16PtrFromString("ChatGPT Winter")
	msg, _ := syscall.UTF16PtrFromString(s)
	syscall.NewLazyDLL("user32.dll").NewProc("MessageBoxW").Call(0, uintptr(unsafe.Pointer(msg)), uintptr(unsafe.Pointer(title)), 0x10)
}
func install(root string) (string, error) {
	sum := sha256.Sum256(overlay)
	dest := filepath.Join(root, "app", fmt.Sprintf(releaseVersion+"-%x", sum[:6]))
	exe := filepath.Join(dest, "ChatGPT Winter.exe")
	if b, err := os.ReadFile(exe); err == nil && sha256.Sum256(b) == sum {
		return exe, nil
	}
	if err := os.MkdirAll(dest, 0700); err != nil {
		return "", err
	}
	f, err := os.CreateTemp(dest, ".overlay-*")
	if err != nil {
		return "", err
	}
	defer os.Remove(f.Name())
	_, err = f.Write(overlay)
	closeErr := f.Close()
	if err != nil {
		return "", err
	}
	if closeErr != nil {
		return "", closeErr
	}
	if err = os.Rename(f.Name(), exe); err != nil {
		return "", err
	}
	return exe, nil
}
func run() error {
	root := os.Getenv("LOCALAPPDATA")
	if root == "" {
		return fmt.Errorf("LOCALAPPDATA bulunamadı")
	}
	root = filepath.Join(root, "ChatGPTWinter")
	if len(os.Args) > 1 && os.Args[1] == "/check-update" {
		if e := checkUpdate(root); e != nil {
			_ = os.WriteFile(filepath.Join(root, "update-error.log"), []byte(e.Error()), 0600)
		}
		return nil
	}
	exe, e := install(root)
	if e != nil {
		return e
	}
	if len(os.Args) > 1 && os.Args[1] == "/prepare" {
		return nil
	}
	cmd := exec.Command(exe)
	cmd.Dir = filepath.Dir(exe)
	if e = cmd.Start(); e != nil {
		return e
	}
	return cmd.Process.Release()
}
func main() {
	runtime.LockOSThread()
	if e := run(); e != nil {
		if len(os.Args) > 1 && os.Args[1] == "/prepare" {
			os.Exit(1)
		}
		message("ChatGPT Winter başlatılamadı.\n\n" + e.Error())
	}
}
