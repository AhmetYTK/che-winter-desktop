package main

import (
	_ "embed"
	"fmt"
	"os"
	"os/exec"
	"path/filepath"
	"runtime"
	"syscall"
	"time"
	"unsafe"
)

//go:embed app.exe
var payload []byte
var user = syscall.NewLazyDLL("user32.dll")
var ole = syscall.NewLazyDLL("ole32.dll")
var shell = syscall.NewLazyDLL("shell32.dll")
var adv = syscall.NewLazyDLL("advapi32.dll")
var kernel = syscall.NewLazyDLL("kernel32.dll")

func wide(s string) *uint16 { p, _ := syscall.UTF16PtrFromString(s); return p }
func ptr(p *uint16) uintptr { return uintptr(unsafe.Pointer(p)) }
func box(s string, flags uintptr) uintptr {
	r, _, _ := user.NewProc("MessageBoxW").Call(0, ptr(wide(s)), ptr(wide("ChatGPT Winter Setup")), flags)
	return r
}
func folder(id uintptr) (string, error) {
	var b [260]uint16
	r, _, _ := shell.NewProc("SHGetFolderPathW").Call(0, id, 0, 0, uintptr(unsafe.Pointer(&b[0])))
	if int32(r) < 0 {
		return "", fmt.Errorf("Windows klasörü bulunamadı: %x", r)
	}
	return syscall.UTF16ToString(b[:]), nil
}

type guid struct {
	A    uint32
	B, C uint16
	D    [8]byte
}

var clsid = guid{0x00021401, 0, 0, [8]byte{0xc0, 0, 0, 0, 0, 0, 0, 0x46}}
var iidLink = guid{0x000214f9, 0, 0, [8]byte{0xc0, 0, 0, 0, 0, 0, 0, 0x46}}
var iidPersist = guid{0x0000010b, 0, 0, [8]byte{0xc0, 0, 0, 0, 0, 0, 0, 0x46}}

func method(obj uintptr, idx int, args ...uintptr) uintptr {
	vt := *(*uintptr)(unsafe.Pointer(obj))
	fn := *(*uintptr)(unsafe.Pointer(vt + uintptr(idx)*unsafe.Sizeof(uintptr(0))))
	a := append([]uintptr{obj}, args...)
	r, _, _ := syscall.SyscallN(fn, a...)
	return r
}
func check(r uintptr) error {
	if int32(r) < 0 {
		return fmt.Errorf("Windows COM hatası: 0x%08x", uint32(r))
	}
	return nil
}
func shortcut(dest, target string) error {
	var link, persist uintptr
	r, _, _ := ole.NewProc("CoInitializeEx").Call(0, 2)
	if e := check(r); e != nil {
		return e
	}
	defer ole.NewProc("CoUninitialize").Call()
	r, _, _ = ole.NewProc("CoCreateInstance").Call(uintptr(unsafe.Pointer(&clsid)), 0, 1, uintptr(unsafe.Pointer(&iidLink)), uintptr(unsafe.Pointer(&link)))
	if e := check(r); e != nil {
		return e
	}
	defer method(link, 2)
	if e := check(method(link, 20, ptr(wide(target)))); e != nil {
		return e
	}
	if e := check(method(link, 9, ptr(wide(filepath.Dir(target))))); e != nil {
		return e
	}
	if e := check(method(link, 7, ptr(wide("ChatGPT için bağımsız kış efektleri")))); e != nil {
		return e
	}
	if e := check(method(link, 17, ptr(wide(target)), 0)); e != nil {
		return e
	}
	if e := check(method(link, 0, uintptr(unsafe.Pointer(&iidPersist)), uintptr(unsafe.Pointer(&persist)))); e != nil {
		return e
	}
	defer method(persist, 2)
	return check(method(persist, 6, ptr(wide(dest)), 1))
}

const key = `Software\Microsoft\Windows\CurrentVersion\Uninstall\ChatGPTWinter`

func registry(root, exe, un string) error {
	var h uintptr
	r, _, _ := adv.NewProc("RegCreateKeyExW").Call(0x80000001, ptr(wide(key)), 0, 0, 0, 0x20006, 0, uintptr(unsafe.Pointer(&h)), 0)
	if r != 0 {
		return syscall.Errno(r)
	}
	defer adv.NewProc("RegCloseKey").Call(h)
	for k, v := range map[string]string{"DisplayName": "ChatGPT Winter", "DisplayVersion": "0.11.0", "Publisher": "che studios", "InstallLocation": root, "DisplayIcon": exe, "UninstallString": "\"" + un + "\" /uninstall"} {
		val, _ := syscall.UTF16FromString(v)
		r, _, _ = adv.NewProc("RegSetValueExW").Call(h, ptr(wide(k)), 0, 1, uintptr(unsafe.Pointer(&val[0])), uintptr(len(val)*2))
		if r != 0 {
			return syscall.Errno(r)
		}
	}
	return nil
}
func running() bool {
	h, _, _ := kernel.NewProc("OpenMutexW").Call(0x100000, 0, ptr(wide(`Local\ChatGPTWinterOverlay_v1`)))
	if h == 0 {
		return false
	}
	kernel.NewProc("CloseHandle").Call(h)
	return true
}
func stopForUpdate() error {
	if !running() {
		return nil
	}
	h, _, e := kernel.NewProc("OpenEventW").Call(0x0002, 0, ptr(wide(`Local\ChatGPTWinterUpdateExit_v1`)))
	if h == 0 {
		return e
	}
	defer kernel.NewProc("CloseHandle").Call(h)
	r, _, e := kernel.NewProc("SetEvent").Call(h)
	if r == 0 {
		return e
	}
	for i := 0; i < 120; i++ {
		if !running() {
			return nil
		}
		time.Sleep(250 * time.Millisecond)
	}
	return fmt.Errorf("Eski uygulama kapanmadı; güncelleme ertelendi")
}
func atomicWrite(dest string, b []byte) error {
	f, e := os.CreateTemp(filepath.Dir(dest), ".winter-*.tmp")
	if e != nil {
		return e
	}
	defer os.Remove(f.Name())
	if _, e = f.Write(b); e != nil {
		f.Close()
		return e
	}
	if e = f.Sync(); e != nil {
		f.Close()
		return e
	}
	if e = f.Close(); e != nil {
		return e
	}
	for i := 0; i < 20; i++ {
		if e = os.Rename(f.Name(), dest); e == nil {
			return nil
		}
		time.Sleep(150 * time.Millisecond)
	}
	return e
}
func autoInstall(root, exe, un string, links []string) error {
	if len(os.Args) != 3 || os.Args[2] != "0.11.0" {
		return fmt.Errorf("Yayın sürümü eşleşmiyor")
	}
	if e := os.MkdirAll(root, 0700); e != nil {
		return e
	}
	// Stage the precompiled application before stopping the existing one.
	f, e := os.CreateTemp(root, ".prepare-*.exe")
	if e != nil {
		return e
	}
	stage := f.Name()
	defer os.Remove(stage)
	if _, e = f.Write(payload); e != nil {
		f.Close()
		return e
	}
	if e = f.Close(); e != nil {
		return e
	}
	cmd := exec.Command(stage, "/prepare")
	cmd.SysProcAttr = &syscall.SysProcAttr{HideWindow: true, CreationFlags: 0x08000000}
	if e = cmd.Run(); e != nil {
		return fmt.Errorf("Yeni sürüm hazırlanamadı: %w", e)
	}
	self, e := os.Executable()
	if e != nil {
		return e
	}
	setupBytes, e := os.ReadFile(self)
	if e != nil {
		return e
	}
	old, e := os.ReadFile(exe)
	if e != nil {
		return e
	}
	oldSetup, e := os.ReadFile(un)
	if e != nil {
		return e
	}
	if e = stopForUpdate(); e != nil {
		return e
	}
	restart := func() error {
		cmd := exec.Command(exe)
		if e := cmd.Start(); e != nil {
			return e
		}
		return cmd.Process.Release()
	}
	if e = atomicWrite(exe, payload); e != nil {
		_ = restart()
		return e
	}
	if e = atomicWrite(un, setupBytes); e != nil {
		_ = atomicWrite(exe, old)
		_ = restart()
		return e
	}
	if e = restart(); e != nil {
		_ = atomicWrite(exe, old)
		_ = atomicWrite(un, oldSetup)
		_ = restart()
		return e
	}
	for _, l := range links {
		_ = shortcut(l, exe)
	}
	_ = registry(root, exe, un)
	return nil
}
func run() error {
	local := os.Getenv("LOCALAPPDATA")
	if local == "" {
		return fmt.Errorf("LOCALAPPDATA bulunamadı")
	}
	root := filepath.Join(local, "Programs", "ChatGPT Winter")
	exe := filepath.Join(root, "ChatGPT Winter.exe")
	un := filepath.Join(root, "Uninstall.exe")
	desktop, e := folder(0x10)
	if e != nil {
		return e
	}
	programs, e := folder(2)
	if e != nil {
		return e
	}
	links := []string{filepath.Join(desktop, "ChatGPT Winter.lnk"), filepath.Join(programs, "ChatGPT Winter.lnk")}
	arg := ""
	if len(os.Args) > 1 {
		arg = os.Args[1]
	}
	if arg == "/auto-update" {
		return autoInstall(root, exe, un, links)
	}
	if arg == "/remove-worker" {
		for i := 0; i < 20; i++ {
			if e = os.RemoveAll(root); e == nil {
				break
			}
			time.Sleep(250 * time.Millisecond)
		}
		if e != nil {
			return e
		}
		for _, l := range links {
			_ = os.Remove(l)
		}
		_ = os.RemoveAll(filepath.Join(local, "ChatGPTWinter", "app"))
		adv.NewProc("RegDeleteKeyW").Call(0x80000001, ptr(wide(key)))
		box("ChatGPT Winter kaldırıldı. Kişisel ayarların korundu.", 0x40)
		return nil
	}
	if arg == "/uninstall" {
		if running() {
			return fmt.Errorf("Önce sağ alttaki kar tanesi simgesinden ChatGPT Winter'ı kapat.")
		}
		if box("ChatGPT Winter kaldırılsın mı?", 0x24) != 6 {
			return nil
		}
		self, e := os.Executable()
		if e != nil {
			return e
		}
		b, e := os.ReadFile(self)
		if e != nil {
			return e
		}
		f, e := os.CreateTemp("", "WinterRemove-*.exe")
		if e != nil {
			return e
		}
		name := f.Name()
		_, e = f.Write(b)
		f.Close()
		if e != nil {
			return e
		}
		cmd := exec.Command(name, "/remove-worker")
		if e = cmd.Start(); e != nil {
			return e
		}
		return cmd.Process.Release()
	}
	if running() {
		return fmt.Errorf("Güncellemeden önce sağ alttaki kar tanesi simgesine sağ tıkla ve Çıkış'ı seç. Sonra Setup'ı yeniden aç.")
	}
	if box("che studios · ChatGPT Winter 0.11 kurulsun mu?\n\nMasaüstü ve Başlat menüsüne simge eklenir. Yönetici izni gerekmez. Bu bağımsız uygulama ChatGPT'nin orijinal dosyalarını değiştirmez.", 0x24) != 6 {
		return nil
	}
	if e = os.MkdirAll(root, 0700); e != nil {
		return e
	}
	if e = atomicWrite(exe, payload); e != nil {
		return e
	}
	self, e := os.Executable()
	if e != nil {
		return e
	}
	if !filepath.IsAbs(self) {
		return fmt.Errorf("Kurulum dosyası bulunamadı")
	}
	if self != un {
		b, e := os.ReadFile(self)
		if e != nil {
			return e
		}
		if e = atomicWrite(un, b); e != nil {
			return e
		}
	}
	for _, l := range links {
		if e = shortcut(l, exe); e != nil {
			return e
		}
	}
	if e = registry(root, exe, un); e != nil {
		return e
	}
	if box("Kurulum tamamlandı. ChatGPT Winter şimdi açılsın mı?", 0x44) == 6 {
		cmd := exec.Command(exe)
		if e = cmd.Start(); e != nil {
			return e
		}
		return cmd.Process.Release()
	}
	return nil
}
func main() {
	runtime.LockOSThread()
	if e := run(); e != nil {
		if len(os.Args) > 1 && os.Args[1] == "/auto-update" {
			_ = os.WriteFile(filepath.Join(os.Getenv("LOCALAPPDATA"), "ChatGPTWinter", "update-error.log"), []byte(e.Error()), 0600)
			os.Exit(1)
		}
		box("İşlem tamamlanamadı:\n\n"+e.Error(), 0x10)
	}
}
