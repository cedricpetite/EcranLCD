# EcranLCD

**Pilote d'écran LCD pour boîtier PC sous Windows : affichage en continu d'une image, avec des tableaux superposés (horloge, disques, réseau, système, températures, veille, matériel), une alarme de surchauffe et le pilotage de l'éclairage ARGB.**

<p>
  <img alt="Windows" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white">
  <img alt=".NET" src="https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white">
  <img alt="C#" src="https://img.shields.io/badge/C%23-WinForms-239120?logo=csharp&logoColor=white">
  <img alt="Statut" src="https://img.shields.io/badge/statut-stable-2ea043">
</p>

![Aperçu de l'écran LCD](docs/apercu.png)

## Sommaire

- [Fonctionnalités](#fonctionnalités)
- [Prérequis](#prérequis)
- [Installation](#installation)
- [Utilisation](#utilisation)
- [Alarme de surchauffe](#alarme-de-surchauffe)
- [Éclairage ARGB](#éclairage-argb)
- [Réglages mémorisés](#réglages-mémorisés)
- [Comment ça marche](#comment-ça-marche)
- [Compilation](#compilation)
- [Dépannage](#dépannage)

## Fonctionnalités

- **Affichage continu** de l'image choisie sur l'écran LCD 360 × 960 du boîtier, sans fenêtre et sans intervention.
- **Tableaux superposés** à l'image, activables individuellement :
  - Horloge
  - Disques (lettre, nom, espace total / utilisé / libre)
  - Réseau (débit montant / descendant + courbes sur 60 s)
  - Système (CPU, RAM, disque, GPU + courbes)
  - Températures CPU / GPU / SSD
  - Mise en veille (délai restant, cible, plage horaire)
  - Matériel (Windows, CPU, GPU, mémoire)
- **Trois thèmes** complets : Classique, Néon, Hologramme.
- **Alarme de surchauffe** configurable (seuil de 60 à 100 °C, 5 secondes de dépassement).
- **Éclairage ARGB** : extinction / rallumage de tous les appareils via OpenRGB, avec sauvegarde de l'état d'origine, et mode automatique 21 h → 7 h.
- **Mise en veille** des écrans (boîtier, PC ou les deux) après un délai d'inactivité, avec une plage horaire optionnelle.
- **Icône de notification** : menu complet au clic droit et récapitulatif de tous les réglages au survol.
- **Cadrage d'image** : fenêtre aux proportions de l'écran pour choisir la zone affichée, avec déplacement et zoom.
- **Démarrage automatique** avec Windows, en un clic depuis le menu.

## Prérequis

- Windows 10 ou 11.
- L'écran LCD du boîtier (USB série, VID `33C3`).
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download) pour le binaire publié en dépendance de framework.
- Facultatif :
  - **LibreHardwareMonitor + PawnIO** pour les températures et la fréquence réelle du CPU (sans eux, les tableaux s'affichent sans ces valeurs).
  - **OpenRGB** (serveur SDK sur le port 6742) pour le pilotage de l'éclairage ARGB.

## Installation

1. Compilez ou récupérez `EcranLCD.exe` (voir [Compilation](#compilation)).
2. Lancez `EcranLCD.exe` : l'icône apparaît dans la zone de notification.
3. Clic droit sur l'icône → **Lancer au démarrage de Windows** si vous le souhaitez.
4. Clic droit → **Choisir une image…** pour sélectionner votre fond et son cadrage.

Aucune fenêtre ne s'ouvre : l'application vit uniquement dans la barre de notification.

## Utilisation

Tout se fait par le menu du clic droit sur l'icône :

| Entrée | Rôle |
|---|---|
| Écran LCD activé | Allume ou éteint l'affichage sur le boîtier |
| Lancer au démarrage de Windows | Ajoute / retire l'entrée au démarrage |
| Choisir une image… | Sélectionne le fond et sa zone d'affichage |
| Recharger l'image | Relit le fichier (après modification externe) |
| Fréquence de rafraîchissement | 0,25 s / 0,5 s / 1 s |
| Alignement des tableaux | En haut ou en bas de l'écran |
| Tableaux affichés | Affiche / masque chaque tableau |
| Mise en veille | Délai, écran concerné, plage horaire |
| Alarme de surchauffe | Activation et seuil de déclenchement |
| Thème | Classique / Néon / Hologramme |
| Éclairage ARGB | RGB ON / OFF / AUTO, ouvrir OpenRGB |
| Quitter | Ferme l'application |

En laissant la souris sur l'icône, un **récapitulatif complet** des réglages s'affiche : écran, image, fréquence, alignement, tableaux, veille, alarme, thème, RGB et démarrage automatique.

## Alarme de surchauffe

Si le **CPU, le GPU ou le SSD** reste **au-dessus du seuil pendant 5 secondes**, un bandeau rouge « SURCHAUFFE » s'affiche sur l'écran LCD avec le composant et sa température, ainsi qu'une notification Windows demandant d'éteindre l'ordinateur.

- Seuil réglable de **60 à 100 °C** (85 °C par défaut).
- L'alarme peut être désactivée depuis le menu.
- Le message disparaît quand la température redescend sous le seuil (marge de 2 °C).
- Elle fonctionne **24 h / 24**, même quand l'écran est en veille : dans ce cas, elle rallume l'écran du boîtier (et celui du PC si la veille les avait éteints).

## Éclairage ARGB

Le mode ARGB est choisissable parmi trois états :

- **RGB ON** : éclairage normal.
- **RGB OFF** : extinction de tous les appareils pilotés par OpenRGB (l'état d'origine est sauvegardé dans `%LOCALAPPDATA%\EcranLCD\argb-snapshot.json` et restauré au rallumage).
- **RGB AUTO** : extinction automatique de 21 h à 7 h, rallumage le reste du temps.

Si OpenRGB n'est pas lancé, l'application tente de le démarrer en mode serveur minimal.

## Réglages mémorisés

Tout est conservé dans `HKCU\Software\EcranLCD` :

| Valeur | Rôle |
|---|---|
| `ImagePath`, `CropPath`, `CropRect` | Image choisie et zone affichée |
| `RefreshInterval` | Fréquence d'envoi (s) |
| `PanelAlignment`, `VisiblePanels` | Alignement et tableaux affichés |
| `Theme` | Thème courant |
| `MonitorSleepMinutes`, `SleepTarget`, `SleepWindow` | Réglages de veille |
| `AlarmEnabled`, `AlarmThreshold` | Alarme de surchauffe |
| `ArgbMode`, `ArgbOff` | État de l'éclairage |
| `Enabled` | Écran LCD allumé / éteint |

Le fichier de journal `%LOCALAPPDATA%\EcranLCD\ecranlcd.log` ne contient que les erreurs.

## Comment ça marche

- **Écran LCD** : port série 9600 8N1 (DTR actif). Au démarrage, l'application envoie `F0 A5 5A 0F` (l'écran renvoie son numéro de série), puis `AA BB 64 CC DD` pour passer en mode affichage, puis le JPEG en continu. Le port est retrouvé via le VID USB `33C3` dans le registre, avec repli sur COM3.
- **Rendu** : l'image de fond et les disques sont composés une seule fois, puis chaque trame ajoute les tableaux et est encodée en JPEG (qualité 92) sur un thread dédié.
- **Capteurs** : LibreHardwareMonitor (PawnIO) pour les températures, les horloges CPU, la mémoire GPU ; `IOCTL_DISK_PERFORMANCE` pour l'activité des disques.
- **Historique** : un anneau horodaté conserve toujours les 60 dernières secondes, quel que soit l'intervalle choisi.

## Compilation

```powershell
dotnet build -c Release

# Exécutable autonome (nécessite le .NET 10 Desktop Runtime)
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o App
```

Les DLL de `Lib/` (LibreHardwareMonitor et ses dépendances) sont copiées à côté de l'exécutable : elles doivent rester présentes dans le dossier de publication.

Modes de diagnostic utiles :

```powershell
EcranLCD.exe --preview [image.jpg]   # enregistre une trame PNG (sans ouvrir l'écran)
EcranLCD.exe --bench                 # mesure le coût du rendu et des relevés
EcranLCD.exe --argb-dump             # liste les appareils vus par OpenRGB
```

## Dépannage

- **L'écran reste noir** : vérifiez le câble USB de l'écran et qu'aucune autre application (ex. MARS GAMING) n'occupe le port série. Consultez `ecranlcd.log`.
- **Pas de températures** : installez LibreHardwareMonitor / PawnIO ; sans droits administrateur, certaines lectures peuvent être indisponibles.
- **RGB sans effet** : vérifiez qu'OpenRGB est installé et que son serveur SDK est actif (port 6742), puis relancez l'action.
- **Démarrage automatique** : l'entrée est dans `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (valeur `EcranLCD`).

---

Projet personnel de [cedricpetite](https://github.com/cedricpetite).
