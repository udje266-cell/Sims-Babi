"""Construit les modèles : python construire.py [nom ...] (tout, sans nom). Demande le module bpy 5.3."""
import importlib
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
MODELS = {}
for module in ('vehicules', 'nature', 'batiments', 'marche', 'villas', 'justice', 'magasin', 'boutiques', 'commerces', 'reperes', 'quartiers', 'supermarches', 'centres', 'logis', 'galeries', 'mobilier', 'secours', 'travail', 'courses', 'cuisine'):
    if os.path.exists(os.path.join(os.path.dirname(os.path.abspath(__file__)), module + '.py')):
        MODELS.update(importlib.import_module(module).MODELS)
for name in sys.argv[1:] or MODELS:
    MODELS[name]()
