"""Dossiers utilisés par les outils. Le dépôt d'UMA n'est pas copié dans le jeu : UMA=<son dossier> avant de lancer un script."""
import os
ICI = os.path.dirname(os.path.abspath(__file__)) + '/'
UMA3 = os.path.join(os.environ.get('UMA', 'UMA'), 'UMAProject/Assets/UMA/UMA3/')
MODELES = os.path.abspath(ICI + '../../Assets/SimsBabi/Resources/Modeles') + '/'
TRAVAIL = os.environ.get('UMA_TRAVAIL', '/tmp/uma-travail') + '/'
os.makedirs(TRAVAIL, exist_ok=True)
