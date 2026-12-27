"""The animals. Each file has the coat and the small parts of one kind, and `sizes.py` has the measures of all."""

from importlib import import_module

from . import sizes

# The file with the function that makes the animal. Its name is the name of the animal in small letters.
KINDS = {"Stag": "deer", "Doe": "deer", "Fawn": "deer", "Ewe": "sheep", "Ram": "sheep", "Lamb": "sheep", "Rabbit": "rabbit", "Kit": "rabbit", "WatchDog": "dog", "HouseDog": "dog", "SlenderDog": "dog", "Cat": "cat", "Ox": "cattle", "Donkey": "donkey", "Boar": "pig", "Sow": "pig", "Piglet": "pig"}
LEVELS = 4


def make(name, level):
    return getattr(import_module(f".{KINDS[name]}", __name__), name.lower())(level)


def measures_of(name):
    return getattr(sizes, name.upper())
