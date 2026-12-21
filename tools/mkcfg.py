import os, json, re, shutil, xml.etree.ElementTree as ET
base = r"C:\OpenCode\Streamradio"
orig = os.path.join(base, "orig_pkg2")
tree = ET.parse(os.path.join(orig, "MediaPortalExtension.xml"))
root = tree.getroot()
files = []
seen = set()
def add(local, dest):
    if dest in seen:
        return
    seen.add(dest)
    files.append({"local": local, "dest": dest})
# collect original files, build scaled Titan skin for Blue3Wide
titan_dir = os.path.join(base, "skin_titan")
if os.path.exists(titan_dir):
    shutil.rmtree(titan_dir)
for item in root.iter("FileItem"):
    zipname = item.findtext("ZipFileName")
    dest = item.findtext("DestinationFilename")
    local = os.path.join(orig, zipname.replace("\\", os.sep))
    if not dest or not os.path.exists(local):
        continue
    if dest.lower().endswith("mystreamradio.dll"):
        continue
    add(local, dest)
    if dest.startswith("%Skin%\\Blue3Wide\\"):
        rel = dest[len("%Skin%\\Blue3Wide\\"):]
        tdest = "%Skin%\\Titan\\" + rel
        if rel.lower().endswith(".xml"):
            tlocal = os.path.join(titan_dir, rel)
            os.makedirs(os.path.dirname(tlocal), exist_ok=True)
            text = open(local, encoding="utf-8-sig").read()
            def scale(m):
                return "%s%d%s" % (m.group(1), int(round(int(m.group(2)) * 1.5)), m.group(3))
            text = re.sub(r"(<(?:posX|posY|width|height)>)(\d+)(</(?:posX|posY|width|height)>)", scale, text)
            open(tlocal, "w", encoding="utf-8").write(text)
            add(tlocal, tdest)
        else:
            add(local, tdest)
dll = os.path.join(base, "src", "MyStreamRadio", "bin", "Release", "MyStreamRadio.dll")
files.insert(0, {"local": dll, "dest": "%Plugins%\\Windows\\MyStreamRadio.dll"})
cfg = {
    "name": "Streamradio",
    "id": "98e3e22c-1c11-420a-9716-25fdf5212128",
    "version": [0, 6, 5, 999],
    "author": "Mark Koenig (kroko); 1.39 port by gheitmann",
    "homepage": "https://github.com/gheitmann/Streamradio",
    "forum_page": "https://forum.team-mediaportal.com/threads/streamradio.55812/",
    "description": "Streamradio (MyStreamRadio) for MediaPortal 1.39",
    "release_date": "2026-12-21T00:00:00",
    "files": files,
}
os.makedirs(os.path.join(base, "packaging"), exist_ok=True)
open(os.path.join(base, "packaging", "mpe1.json"), "w", encoding="utf-8").write(json.dumps(cfg, indent=2, ensure_ascii=False) + "\n")
print("files", len(files))
