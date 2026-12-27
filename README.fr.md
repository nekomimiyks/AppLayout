# AppLayout

[日本語](README.md) · [English](README.en.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [한국어](README.ko.md) · [Español](README.es.md) · **Français** · [Deutsch](README.de.md) · [Português (Brasil)](README.pt.md)

AppLayout enregistre la position et la taille de vos fenêtres Windows et restaure la disposition enregistrée. Il prend en charge plusieurs moniteurs et les fenêtres agrandies.

Dans « À propos », vous pouvez évaluer l’application dans le Microsoft Store et proposer une fonctionnalité ou signaler un bug sur GitHub.

## Téléchargement

[Télécharger la dernière version depuis GitHub Releases](https://github.com/nekomimiyks/AppLayout/releases/latest)

Exécutez `AppLayout-Setup.exe`, puis ouvrez AppLayout depuis le menu Démarrer. Sauvegardez et restaurez les paramètres avec un fichier JSON.
Le programme d’installation peut créer un raccourci sur le bureau. Activez la recherche automatique de mises à jour dans les paramètres pour être averti des nouvelles versions sur GitHub. Le bouton de mise à jour lance le programme d’installation.

## Premiers pas

1. Déplacez et redimensionnez la fenêtre à enregistrer.
2. Activez la ligne correspondante (**ON**) dans AppLayout pour enregistrer la disposition.
3. Cliquez sur **Appliquer la disposition** pour retrouver les positions enregistrées. Laissez **Activer les dispositions** activé pour que la restauration soit automatique.

Désactivez une ligne (**OFF**) pour supprimer sa disposition enregistrée. Utilisez **Modifier** pour ajuster les coordonnées ou la règle de correspondance, et sélectionnez **Ouvrir les paramètres** pour choisir la langue.

Enregistrez des dispositions différentes pour chaque configuration d’écran. Après avoir connecté ou déconnecté un écran, attendez la mise à jour de la configuration, puis placez vos fenêtres et activez leurs lignes. AppLayout sélectionne les dispositions enregistrées lorsque cette configuration revient. La sauvegarde inclut toutes les configurations. Les anciennes dispositions sont associées à la première configuration détectée.

Dans la fenêtre de modification, saisissez le chemin de lancement ou choisissez un fichier EXE avec Parcourir. Si le chemin de l’application ouverte diffère, vous pouvez utiliser son chemin actuel. Confirmez pour enregistrer. À la connexion, AppLayout place les fenêtres ouvertes, puis lance les applications enregistrées encore absentes environ 10 secondes après la première vérification.

Au démarrage, AppLayout restaure une seule fois la position et la taille des fenêtres enregistrées réduites. Activez « Garder les fenêtres réduites » dans les paramètres pour éviter cette restauration. Les fenêtres réduites par la suite restent réduites.

## Grille

La nouvelle grille permet de répartir les applications ouvertes sur 18 lignes et 18 colonnes au maximum. Les fenêtres s’ajustent en temps réel.

![Grille](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/fr/split.png)

1. Ouvrez Grille depuis la fenêtre principale ou la zone de notification. Ctrl + Alt + Z ouvre la grille avec l’application active sélectionnée.
2. Choisissez l’écran, puis le nombre de lignes à gauche et de colonnes en bas. Deux lignes et quatre colonnes donnent huit zones.
3. Faites glisser la souris depuis l’intérieur d’une case vers les cases voisines pour les fusionner. Faites glisser une application de la liste vers une zone pour déplacer sa fenêtre immédiatement.
4. Les séparateurs sont verrouillés par défaut. Activez Déplacer les séparateurs pour régler la largeur et la hauteur à la souris.
5. Sélectionnez Placer et enregistrer. Si aucune application n’est enregistrée, vous pouvez aussi choisir Placer une fois. Ctrl + Z annule la dernière modification et Échap rétablit la disposition initiale.

## Sauvegarder et restaurer les paramètres

Sur l’ancien PC, ouvrez les paramètres et créez une sauvegarde JSON. Copiez le fichier sur le nouveau PC et choisissez **Restaurer une sauvegarde**. Vérifiez les écrans avant de réactiver la disposition automatique.

## Captures d’écran

![Fenêtre principale en mode sombre](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/fr/main-dark.png)

![Fenêtre principale en mode clair](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/fr/main-light.png)

![Paramètres et sauvegarde](https://raw.githubusercontent.com/nekomimiyks/AppLayout/dd06858d45e80542019d2c39163278e480d8cae4/fr/settings-backup.png)

En bas à droite, ouvrez À propos d’AppLayout pour voir la version en cours et les liens vers les applications publiées. Si l’application Microsoft Store ne peut pas s’ouvrir, le lien s’ouvre dans le navigateur par défaut.


## Compiler à partir du code source

Exécutez la commande suivante dans PowerShell sous Windows. Le compilateur .NET Framework de Windows génère `AppLayout.exe`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## Licence

[MIT License](LICENSE) · [Politique de confidentialité](docs/PRIVACY.md)
