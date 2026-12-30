#!/usr/bin/env python3
"""Fills the empty App Store screenshot slots of the version being edited. Never removes or replaces a picture.

store_upload.py list | upload <pictures folder>
"""
import base64, hashlib, os, sys, time
from pathlib import Path

import jwt
import requests

API = "https://api.appstoreconnect.apple.com/v1"
APP = "6853553780"
EDITABLE = {"PREPARE_FOR_SUBMISSION", "REJECTED", "METADATA_REJECTED", "DEVELOPER_REJECTED", "INVALID_BINARY"}
PICTURES = ["01-home", "02-level", "03-level-ocean", "04-level-sumie", "05-styles", "06-levels"]
# Folder of pictures -> the API's name for the slot. Apple does not document the Duo names yet.
SLOTS = {
    "iphone-dynamic-island-large": "APP_IPHONE_67",
    "iphone-dynamic-island-medium": "APP_IPHONE_61",
    "iphone-face-id-large": "APP_IPHONE_65",
    "iphone-face-id-medium": "APP_IPHONE_58",
    "iphone-home-button-large": "APP_IPHONE_55",
    "iphone-home-button-medium": "APP_IPHONE_47",
    "iphone-home-button-4": "APP_IPHONE_40",
    "iphone-home-button-3-5": "APP_IPHONE_35",
    "ipad-13": "APP_IPAD_PRO_3GEN_129",
    "ipad-12-9": "APP_IPAD_PRO_129",
    "ipad-11": "APP_IPAD_PRO_3GEN_11",
    "ipad-10-5": "APP_IPAD_105",
    "ipad-9-7": "APP_IPAD_97",
    "iphone-duo-outer": "APP_IPHONE_DUO",
}
WAIT_SECONDS = 180


def token():
    now = int(time.time())
    key = base64.b64decode(os.environ["ASC_KEY_P8_BASE64"]).decode()
    claims = {"iss": os.environ["ASC_ISSUER_ID"], "iat": now, "exp": now + 900, "aud": "appstoreconnect-v1"}
    return jwt.encode(claims, key, algorithm="ES256", headers={"kid": os.environ["ASC_KEY_ID"]})


def call(method, path, body=None):
    url = path if path.startswith("http") else API + path
    answer = requests.request(method, url, json=body, headers={"Authorization": "Bearer " + token()}, timeout=60)
    if not answer.ok:
        raise RuntimeError(f"{method} {path}: {answer.status_code} " + "; ".join(e.get("detail", "") for e in answer.json().get("errors", [])))
    return answer.json() if answer.content else {}


def rows(path):
    page = call("GET", path)
    found = page["data"]
    while page.get("links", {}).get("next"):
        page = call("GET", page["links"]["next"])
        found += page["data"]
    return found


def add_picture(set_id, file):
    data = file.read_bytes()
    shot = call("POST", "/appScreenshots", {"data": {
        "type": "appScreenshots",
        "attributes": {"fileName": file.parent.name + "-" + file.name, "fileSize": len(data)},
        "relationships": {"appScreenshotSet": {"data": {"type": "appScreenshotSets", "id": set_id}}}}})["data"]
    for part in shot["attributes"]["uploadOperations"]:
        headers = {h["name"]: h["value"] for h in part["requestHeaders"]}
        chunk = data[part["offset"]:part["offset"] + part["length"]]
        requests.request(part["method"], part["url"], data=chunk, headers=headers, timeout=120).raise_for_status()
    call("PATCH", "/appScreenshots/" + shot["id"], {"data": {
        "type": "appScreenshots", "id": shot["id"],
        "attributes": {"uploaded": True, "sourceFileChecksum": hashlib.md5(data).hexdigest()}}})


def states(set_id):
    return [(s["attributes"].get("assetDeliveryState") or {}).get("state") for s in rows(f"/appScreenshotSets/{set_id}/appScreenshots")]


def main():
    mode = sys.argv[1]
    folder = Path(sys.argv[2]) if mode == "upload" else None
    versions = [v for v in rows(f"/apps/{APP}/appStoreVersions") if v["attributes"]["appStoreState"] in EDITABLE]
    if len(versions) != 1:
        sys.exit(f"Expected one version open for editing, found {len(versions)}")
    print("version", versions[0]["attributes"]["versionString"], versions[0]["attributes"]["appStoreState"])
    failed = False
    for text in rows(f"/appStoreVersions/{versions[0]['id']}/appStoreVersionLocalizations"):
        sets = {s["attributes"]["screenshotDisplayType"]: s["id"] for s in rows(f"/appStoreVersionLocalizations/{text['id']}/appScreenshotSets")}
        print("language", text["attributes"]["locale"])
        for name, set_id in sets.items():
            print("  has", name, states(set_id))
        if mode != "upload":
            continue
        filled = {}
        for size, slot in SLOTS.items():
            try:
                if slot in sets and states(sets[slot]):
                    print("  kept", slot)
                    continue
                set_id = sets.get(slot) or call("POST", "/appScreenshotSets", {"data": {
                    "type": "appScreenshotSets", "attributes": {"screenshotDisplayType": slot},
                    "relationships": {"appStoreVersionLocalization": {"data": {"type": "appStoreVersionLocalizations", "id": text["id"]}}}}})["data"]["id"]
                filled[slot] = set_id
                for picture in PICTURES:
                    add_picture(set_id, folder / size / (picture + ".jpg"))
                print("  sent", slot)
            except (RuntimeError, requests.RequestException) as problem:
                failed = True
                print("  FAILED", slot, problem)
        deadline = time.time() + WAIT_SECONDS
        while filled:
            now = {slot: states(set_id) for slot, set_id in filled.items()}
            if time.time() > deadline or all(s in ("COMPLETE", "FAILED") for one in now.values() for s in one):
                break
            time.sleep(10)
        for slot in filled:
            print("  now", slot, now[slot])
            failed |= now[slot] != ["COMPLETE"] * len(PICTURES)
    sys.exit(1 if failed else 0)


main()
