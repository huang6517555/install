import importlib

module = importlib.import_module("plugin")
with open("settings.json", "r", encoding="utf-8") as handle:
    settings = handle.read()
