package main

import (
	"crypto/ed25519"
	"encoding/base64"
	"io"
	"os"
	"testing"
)

func TestPublisherInterop(t *testing.T) {
	if os.Getenv("WINTER_INTEROP") != "1" {
		t.Skip("requires locally signed test setup")
	}
	key, err := base64.StdEncoding.DecodeString(os.Getenv("WINTER_PUBLIC_KEY"))
	if err != nil {
		t.Fatal(err)
	}
	raw, err := os.ReadFile("../dist/manifest.json")
	if err != nil {
		t.Fatal(err)
	}
	m, err := verifyManifest(raw, ed25519.PublicKey(key))
	if err != nil {
		t.Fatal(err)
	}
	if m.Version != releaseVersion {
		t.Fatal("version mismatch")
	}
	file, err := os.Open("../dist/che-Winter-Setup.exe")
	if err != nil {
		t.Fatal(err)
	}
	defer file.Close()
	if err = copyVerified(io.Discard, file, m); err != nil {
		t.Fatal(err)
	}
}
