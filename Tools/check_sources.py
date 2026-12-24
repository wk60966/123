"""Offline check of the source distribution. Run before making edits."""
import hashlib
import json
from pathlib import Path
import re
import sys
import unicodedata
import xml.etree.ElementTree as ET
import zipfile

root = Path(__file__).resolve().parents[1]


def verify(flag, description):
    if not flag:
        sys.exit("FAIL: " + description)


def read(path):
    return (root / path).read_text(encoding="utf-8-sig")


entries = read("FILES-SHA256.txt").splitlines()
paths = {unicodedata.normalize("NFC", p.relative_to(root).as_posix()): p
         for p in root.rglob("*") if p.is_file()}
files = set()
for line in entries:
    expected, name = line.split("  ", 1)
    verify(name not in files and name in paths, name)
    files.add(name)
    verify(hashlib.sha256(paths[name].read_bytes()).hexdigest() == expected, name)
    if name.endswith((".csproj", ".xaml", ".manifest")):
        ET.parse(paths[name])
    if name.endswith("/scene.json"):
        meta = json.loads(read(name))
        verify(all(meta[k] in paths for k in ("Wallpaper", "SaladImageUri")), name)

solution = read("Winter.sln")
projects = [item.replace("\\", "/") for item in
            re.findall(r'^Project\([^\n]+?\) = "[^"]+", "([^"]+\.csproj)"', solution, re.M)]
verify(projects and projects[0] == "Winter.csproj", "startup project")
verify(len(set(projects)) == len(projects) and
       set(projects) == {f for f in files if f.endswith(".csproj")}, "solution project list")
for name in projects:
    for ref in ET.parse(paths[name]).iter("ProjectReference"):
        path = (paths[name].parent / ref.attrib["Include"].replace("\\", "/")).resolve()
        verify(path.relative_to(root).as_posix() in projects, f"unloaded reference {name}: {path}")

with zipfile.ZipFile(root / "Examples" / "Polaris.nrst") as z:
    verify(z.testzip() is None and z.namelist() == ["scene.json"], "sample CRC")
    project = json.loads(z.read("scene.json"))
    score = project["Effects"]["Orbit"]
    native = json.loads(read("Examples/North.polaris"))
    verify(project["Template"] == native["id"] == "winter", "template")
    verify(project["ShowSeconds"] and project["SchemaVersion"] == 4, "clock / schema")
    for field, web in (("Paths", "paths"), ("Keys", "keys"), ("Panels", "tiles")):
        verify(score[field] == native[web], field)
    verify(len(score["Paths"]) == 10 and score["Panels"][0]["Mode"] == "event", "score")

page = read("Polaris-100.html")
code = "\n".join(read("Polaris/" + n + ".js") for n in ("model", "winter", "paint", "export", "interface"))
art = page.split('id="data" type="application/json">', 1)[1].split("</script>", 1)[0]
verify(len(json.loads(art)) == 8, "catalogue")
verify(read("Polaris/shell.html").replace("ASSETS_HERE", art).replace("CODE_HERE", code) == page, "bundled studio")
count = sum(len(re.findall(r"\[(?:Fact|InlineData)\b", read(f))) for f in files
            if f.startswith("Tests/") and f.endswith(".cs"))
verify(count == 462 and f"passed -ne {count}" in read("Check-And-Test.cmd"), "case count")
for f in ("Check-And-Test.cmd", "Build-Release.cmd", "Services/ViewVerification.cs"):
    verify("OK. WPF 100.0," in read(f), f)
print(f"OK: {len(entries)} hashes, XML, scenes, studio, example, {count} test declarations.")
print("Static checks only. Run Check-And-Test.cmd on Windows.")
