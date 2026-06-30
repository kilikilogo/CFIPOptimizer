# CF IP Optimizer

Windows UI tool for selecting faster Cloudflare IPs. It supports custom IPv4, CIDR and start-end ranges.

## What's improved in v2

- Dark polished desktop UI with cleaner controls, status counters and sortable-looking result table.
- TLS speed test now forces TLS 1.2 first, then falls back to system TLS negotiation.
- Download test uses multiple fallback paths: `/__down?bytes=...`, `/cdn-cgi/trace`, and `/`.
- If the connection times out after receiving data, the tool now calculates speed from partial data instead of marking it as a total failure.
- Result status now shows useful failure reasons such as `connect timeout`, `TLS failed`, `read timeout`, or `partial timeout`.

## Range input examples

```text
104.16.0.0/13
172.64.0.1
198.41.128.1-198.41.128.254
```

Separators can be new lines, spaces, commas or semicolons.

## Tips

- Start with `Sample` between 128 and 1024. Large CIDR ranges can take a long time.
- Keep `SNI host` as `speed.cloudflare.com` unless you know another Cloudflare-proxied hostname that works better in your network.
- If many rows show TCP usable but speed failed, lower `Threads`, increase `Timeout`, or use a smaller range first.
- CSV exports are saved to `Documents\CFIPOptimizer`.

## Build

This is a single-file C# WinForms app and can be built with the Windows .NET Framework compiler:

```powershell
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /target:winexe /platform:x64 /optimize+ /out:CFIPSelector.exe /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll Program.cs
```
