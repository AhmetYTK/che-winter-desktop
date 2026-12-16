package main

import (
	"crypto/ed25519"
	"crypto/rand"
	"crypto/sha256"
	"encoding/json"
	"fmt"
	"io"
	"os"
	"path/filepath"
	"strings"
	"testing"
	"time"
)

func TestVersions(t *testing.T) {
	for _, v := range []struct {
		a, b string
		want bool
	}{{"0.10.0", "0.9.0", true}, {"0.10.0", "0.10.0", false}, {"0.9.9", "0.10.0", false}, {"1.0.0", "0.99.99", true}, {"01.0.0", "0.10.0", false}} {
		if newer(v.a, v.b) != v.want {
			t.Fatalf("version check: %v", v)
		}
	}
}
func TestSignedManifest(t *testing.T) {
	pub, priv, e := ed25519.GenerateKey(rand.Reader)
	if e != nil {
		t.Fatal(e)
	}
	m := releaseManifest{"0.11.0", installerURL("0.11.0"), strings.Repeat("a", 64), 100}
	payload, _ := json.Marshal(m)
	s := signedManifest{payload, ed25519.Sign(priv, payload)}
	raw, _ := json.Marshal(s)
	got, e := verifyManifest(raw, pub)
	if e != nil || got != m {
		t.Fatalf("valid signature: %v", e)
	}
	s.Payload[0] ^= 1
	raw, _ = json.Marshal(s)
	if _, e := verifyManifest(raw, pub); e == nil {
		t.Fatal("tampering accepted")
	}
	m.URL = "http://example.invalid/setup.exe"
	payload, _ = json.Marshal(m)
	s = signedManifest{payload, ed25519.Sign(priv, payload)}
	raw, _ = json.Marshal(s)
	if _, e := verifyManifest(raw, pub); e == nil {
		t.Fatal("non-HTTPS accepted")
	}
	m.URL = installerURL("0.11.0")
	m.Size = maxInstaller + 1
	payload, _ = json.Marshal(m)
	s = signedManifest{payload, ed25519.Sign(priv, payload)}
	raw, _ = json.Marshal(s)
	if _, e := verifyManifest(raw, pub); e == nil {
		t.Fatal("oversized installer accepted")
	}
}

func TestInstaller(t *testing.T) {
	m := releaseManifest{Size: 4, SHA256: fmt.Sprintf("%x", sha256.Sum256([]byte("good")))}
	for _, body := range []string{"good", "evil", "goo", "good!"} {
		if (copyVerified(io.Discard, strings.NewReader(body), m) == nil) != (body == "good") {
			t.Fatal(body)
		}
	}
}

func TestTrust(t *testing.T) {
	pub, priv, _ := ed25519.GenerateKey(rand.Reader)
	other, _, _ := ed25519.GenerateKey(rand.Reader)
	m := releaseManifest{"0.12.0", installerURL("0.12.0"), strings.Repeat("0", 64), 1}
	payload, _ := json.Marshal(m)
	raw, _ := json.Marshal(signedManifest{payload, ed25519.Sign(priv, payload)})
	for _, key := range []ed25519.PublicKey{nil, other} {
		if _, err := verifyManifest(raw, key); err == nil {
			t.Fatal("wrong key")
		}
	}
	for _, u := range []string{installerURL("0.13.0"), "https://example.org/setup.exe", m.URL + "?x=1"} {
		m.URL = u
		payload, _ = json.Marshal(m)
		raw, _ = json.Marshal(signedManifest{payload, ed25519.Sign(priv, payload)})
		if _, err := verifyManifest(raw, pub); err == nil {
			t.Fatal(u)
		}
	}
	for _, u := range []string{"https://github.com.evil.org", "https://evil@github.com", "http://github.com", "https://github.com:9000"} {
		if httpsOnly(u) {
			t.Fatal(u)
		}
	}
	if !httpsOnly(feedURL) || !httpsOnly("https://release-assets.githubusercontent.com/a") {
		t.Fatal("GitHub blocked")
	}
}

func TestSchedule(t *testing.T) {
	root := t.TempDir()
	if !updateAllowed(root) {
		t.Fatal("defaults")
	}
	if err := os.WriteFile(filepath.Join(root, "settings.ini"), []byte("snow=1\r\nautoUpdate=0\r\n"), 0600); err != nil {
		t.Fatal(err)
	}
	if updateAllowed(root) {
		t.Fatal("opt-out ignored")
	}
	last := time.Date(2026, 1, 1, 0, 0, 0, 0, time.UTC)
	for _, h := range []int{-1, 0, 23, 24, 25} {
		if recentCheck(last.Format(time.RFC3339), last.Add(time.Duration(h)*time.Hour)) != (h >= 0 && h < 24) {
			t.Fatal(h)
		}
	}
}
