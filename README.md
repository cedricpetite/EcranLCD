# EcranLCD

> **Pilotez l'écran LCD de votre boîtier PC.** Une image en continu sur l'écran 360 × 960 du boîtier, des tableaux superposés (horloge, disques, réseau, FPS du jeu, système, températures, veille, matériel, ventilateurs, alimentation, GPU avancé, SSD, mémoire, réseau avancé, audio, processeurs logiques), une alarme de surchauffe et le pilotage de l'éclairage ARGB - le tout depuis la zone de notification.

[![plateforme](https://img.shields.io/badge/plateforme-Windows%2010%2F11-blue)](https://img.shields.io/badge/plateforme-Windows%2010%2F11-blue)
[![langage](https://img.shields.io/badge/langage-C%23%20%2F%20.NET%2010-512BD4)](https://img.shields.io/badge/langage-C%23%20%2F%20.NET%2010-512BD4)
[![écran](https://img.shields.io/badge/%C3%A9cran-LCD%20360%C3%97960-lightgrey)](https://img.shields.io/badge/%C3%A9cran-LCD%20360%C3%97960-lightgrey)
[![statut](https://img.shields.io/badge/statut-stable-green)](https://img.shields.io/badge/statut-stable-green)
[![tests](https://github.com/cedricpetite/EcranLCD/actions/workflows/tests.yml/badge.svg)](https://github.com/cedricpetite/EcranLCD/actions/workflows/tests.yml)

---

| Écran LCD (normal) | Mode performance en jeu | Processeurs logiques | Fenêtre « Disposition des tableaux » |
|:---:|:---:|:---:|:---:|
| <img src="docs/apercu.png" width="195" alt="Aperçu de l'écran LCD"> | <img src="docs/performance.png" width="195" alt="Mode performance en jeu"> | <img src="docs/processeurs.png" width="195" alt="Tableau Processeurs logiques"> | <img src="docs/disposition.png" width="330" alt="Fenêtre Disposition des tableaux"> |

---

## Présentation

EcranLCD est prévu pour le boîtier PC **MARS GAMING MC-3TCORELCD** : il remplace l'application d'origine du boîtier par un pilote léger et sans fenêtre, qui envoie en continu l'image choisie sur l'écran LCD USB du boîtier et y superpose des tableaux d'informations en temps réel.

C'est une application **tray uniquement** : aucune fenêtre, aucun écran de démarrage. On la configure par le clic droit sur son icône, et le survol de celle-ci affiche un récapitulatif de tous les réglages actifs.

L'écran est retrouvé automatiquement (VID USB `33C3`), et tout est mémorisé dans le registre : l'application redémarre exactement dans l'état où on l'a laissée.

---

## Fonctionnalités principales

### 🖥 Affichage

- **Image en continu** sur l'écran LCD 360 × 960, sans transformation inutile (JPEG encodé une fois par trame).
- **Fréquence réglable** : 0,25 s, 0,5 s ou 1 s.
- **Cadence accélérée en jeu** : pendant une partie, l'écran est rafraîchi toutes les 100 ms pour des graphiques fluides, puis la fréquence choisie est rétablie.
- **Alignement des tableaux** en haut ou en bas de l'écran.
- **Tableaux activables individuellement** : chacun peut être masqué sans toucher aux autres. Les sept tableaux de capteurs avancés (Ventilateurs, Alimentation, GPU avancé, SSD, Mémoire, Réseau avancé, Audio) sont décochés par défaut pour ne pas dépasser la hauteur de l'écran ; ils s'activent dans la fenêtre de disposition. Le tableau **Processeurs logiques** est exclusif : le sélectionner décoche tous les autres tableaux et remplit toute la hauteur de l'écran ; cocher un autre tableau le décoche automatiquement.
- **Remplissage automatique réglable** : si la pile n'occupe pas toute la hauteur, les tableaux à graphique (Réseau, FPS, Système) s'étirent pour occuper 100 % de l'écran ; dans la fenêtre de disposition, une case **Auto** à côté de Réseau et de Système permet de désactiver cet étirement pour chacun (le tableau garde alors sa taille naturelle). L'horloge se réduit au contraire si tout ne tient pas.
- **Disposition visuelle** : une fenêtre réunit la liste de tous les tableaux (cases à cocher, plus une case « Auto » pour Réseau et Système, et le tableau exclusif « Processeurs logiques »), un aperçu de l'écran LCD à l'échelle - qui ne montre que les tableaux cochés, déplaçables par glisser -, un aperçu en direct de la trame réellement affichée avec la disposition en cours d'édition, l'alignement des tableaux, la fréquence de rafraîchissement et une liste déroulante « Processeurs logiques » pour choisir entre 1 colonne × 20 lignes et 2 colonnes × 10 lignes. La validation est refusée si la pile dépasse l'écran.
- **Horloge élastique** : elle se réduit automatiquement (police comprise) pour que tous les autres tableaux visibles tiennent entièrement dans l'écran.
- **Extinction de l'écran** d'un clic (l'image noire remplace l'affichage).
- **Températures dans la zone de notification** : CPU Package du Core i5-14600K en vert et cœur de la Radeon RX 9060 XT en bleu. Le tableau Températures affiche les mêmes mesures lorsque ces capteurs sont disponibles. CPU est à gauche de GPU dans la barre des tâches, comme dans TrafficMonitor. Windows choisit si les icônes sont visibles sur la barre des tâches ou sous `^`.
- **TrafficMonitor** : sous-menu du clic droit avec **Activer**, **Police…** et **Disposition…**. La famille et la taille sont modifiables de 6 à 14 points ; par défaut, le bandeau utilise **Segoe UI gras 9 pt**. Affiche les débits réseau montant et descendant en MB/s, la charge CPU/GPU, la RAM utilisée, l’activité des disques et le trafic cumulé du jour. Le total est compté pendant qu’EcranLCD tourne, conservé entre deux lancements et remis à zéro chaque jour. Le bandeau transparent occupe l’espace libre dans la barre des tâches de l’écran principal Windows, quelle que soit la fenêtre active. Les libellés gardent leur position quand les valeurs changent. CPU et GPU reprennent les couleurs de leurs icônes de température. MEM et HDD utilisent un violet pastel. TOTAL TRAFFIC utilise un jaune pastel.
  - **Disposition…** : coche les mesures à afficher, puis utilise **Monter** et **Descendre** pour modifier leur ordre. Le bandeau remplit chaque colonne de haut en bas, puis passe à la suivante. L’ordre et le mode sont conservés entre deux lancements.
  - **Aperçu et priorités** : l’aperçu indique le rendu et la largeur disponible sur la barre des tâches principale. Sélectionne une mesure puis coche **Prioritaire** pour la marquer. Si le bandeau compact complet ne tient pas, seules les mesures cochées et prioritaires sont affichées, dans l’ordre de la liste. Si nécessaire, celles en fin de liste sont retirées jusqu’à ce que le bandeau tienne. Le mode **Normal** conserve sa disposition complète.
  - **Mesures en option** : températures CPU Package, cœur et hotspot GPU, SSD ; fréquences et puissances CPU/GPU ; RAM en %, VRAM en Go ou en % ; débits de lecture/écriture des disques et espace libre du volume Windows ; vitesses de la pompe et des ventilateurs du boîtier et du GPU ; latence et pertes vers la passerelle locale, signal Wi-Fi ; volume et état muet. Une mesure indisponible affiche `—`.
  - **Mode Automatique** : utilise la disposition normale si elle tient, puis la disposition compacte au besoin. Le mode **Compact** réduit la police, les espacements et le nombre de décimales. Le bandeau reste disponible lorsque le LCD est éteint et se masque lors d’un plein écran sur l’écran principal ou si aucune disposition autorisée ne tient.

### 📊 Tableaux superposés

- **Horloge** : heure courante, en grand.
- **Disques** : lettre, nom, espace total / utilisé / libre pour chaque disque fixe ou amovible - l'espace libre passe en rouge quand il devient critique (moins de 10 % ou moins de 5 Go).
- **Réseau** : débits montant et descendant lissés sur 2 secondes, avec les courbes des 60 dernières secondes dont la couleur évolue avec le débit (jusqu'à 100 Mo/s en réception et 150 Mo/s en émission).
- **FPS du jeu** : images par seconde du jeu au premier plan, avec la courbe des 60 dernières secondes et le nombre d'images affiché en grand, en jaune translucide, au centre du graphique - affiché uniquement en mode performance. Le nombre reste sur une seule ligne et sa taille s'ajuste pour occuper la largeur de l'écran.
- **Système** : quatre courbes (CPU, RAM, disque, GPU), les valeurs courantes et le débit disque en lecture/écriture.
- **Processus** : les trois applications les plus gourmandes en CPU, avec leur consommation CPU et leur mémoire.
- **Températures** : CPU, GPU et SSD avec jauges colorées.
- **Ventilateurs** : régime en tr/min de la pompe, du boîtier (régime maximal des ventilateurs de châssis) et du GPU, avec jauges et couleurs. Les vitesses de la pompe et du boîtier sont corrigées (canaux 2 et 3 inversés), et la ligne CPU est retirée.
- **Alimentation** : puissances CPU et GPU, consommation totale estimée (CPU + GPU + 60 W pour le reste), tensions CPU, GPU, +3,3 V, +5 V, +12 V et +3 V veille lorsqu'elles sont disponibles.
- **GPU avancé** : températures cœur, hotspot, mémoire et VRM, ventilateur, charge, fréquences cœur et mémoire, et occupation de la VRAM.
- **SSD** : température, usure (pourcentage utilisé), heures de fonctionnement et erreurs SMART signalées pour chaque disque (trois premiers affichés).
- **Mémoire** : occupation (Go utilisés / total et pourcentage), nombre de modules, capacité, type (DDR4, DDR5…), fréquence configurée, emplacements occupés et timings (non exposés par Windows : « Timings n/d »).
- **Réseau avancé** : interface active, adresse IP locale, passerelle, SSID et signal Wi-Fi le cas échéant, débit du lien, latence, gigue et pertes mesurées par ping ICMP WMI vers la passerelle locale uniquement (aucun trafic Internet). Le ping passe par WMI pour rester compatible avec les règles pare-feu de l'application ; l'historique est réinitialisé quand l'interface ou la passerelle change.
- **Audio** : périphérique de sortie par défaut, volume et sourdine via Core Audio.

<img src="docs/capteurs-avances.png" width="195" alt="Sept tableaux de capteurs avancés">
- **Mise en veille** : délai restant avant extinction, cible et plage horaire.
- **Matériel** : version de Windows, processeur (vitesse réelle), carte graphique (VRAM utilisée/totale), mémoire.
- **Processeurs logiques** : tableau **plein écran exclusif** affichant une courbe 0-100 % sur les 60 dernières secondes pour chaque processeur logique (20 processeurs logiques sur ce PC), avec le taux courant de chacun et la moyenne globale. L'affichage se choisit dans une liste déroulante de la fenêtre de disposition : **1 colonne × 20 lignes** (par défaut) ou **2 colonnes × 10 lignes**. Le sélectionner décoche tous les autres tableaux ; il reste affiché pendant les parties même si le mode performance en jeu est actif.

### Refroidissement

- **Clic droit → Refroidissement** : choix indépendant entre **Automatique** et **Vitesse manuelle…** pour le ventilateur général, la pompe et la Radeon RX 9060 XT. Le menu indique les mesures disponibles en pourcentage et en tr/min. En manuel, le curseur et le champ numérique règlent la même consigne.
- Le pilotage utilise les canaux 2 et 3 de la carte ASRock B660 Steel Legend et l’interface ADLX du pilote AMD pour la Radeon. Fermer FanControl avant de passer en manuel : les deux applications ne doivent pas régler les mêmes canaux.
- Le mode manuel est limité à la session. Les consignes minimales sont de 30 % pour les ventilateurs et de 40 % pour la pompe, avec la plage du pilote. EcranLCD rend la main au contrôleur en cas de température excessive, de retour RPM incohérent ou lors d’une fermeture normale. Un arrêt brutal du processus ne permet pas de garantir cette restauration.

### 🎮 FPS du jeu

- **Mode performance en jeu** : pendant une partie, les tableaux Horloge, Disques, Réseau, Matériel et Mise en veille sont masqués automatiquement et un bandeau « MODE PERFORMANCE ACTIVE » apparaît au-dessus des FPS, du système et des températures - les tableaux FPS et Système s'étirent alors pour remplir tout l'écran. La configuration normale revient à la fermeture du jeu ou quand il quitte le plein écran (réglage « Mode performance en jeu » dans le menu, actif par défaut). Si le tableau **Processeurs logiques** est sélectionné, il reste seul affiché plein écran et la cadence accélérée en jeu s'applique à ses courbes.

- **Mesure automatique** des images par seconde du jeu au premier plan (fenêtre plein écran) : FPS glissant sur la dernière seconde, rafraîchi à la cadence de l'écran, avec un graphique sur 60 secondes dont l'échelle part de 0-200 FPS et s'agrandit automatiquement par pas de 50 FPS si le jeu dépasse (la courbe reste bornée au panneau).
- **Affichage lié à la partie** : le tableau apparaît quand un jeu plein écran est lancé et disparaît quand il est fermé ou passe au second plan - le graphique repart de zéro à chaque nouveau jeu.
- **Courbe colorée selon les FPS** : verte (≥ 60, fluide), ambre (30 à 60), rouge (< 30, saccadé) - segment par segment - et le nombre d'images par seconde est affiché en grand, en jaune translucide, au centre du graphique.
- **Statistiques de la partie** sous le graphique : moyenne, 1 % low, 0,1 % low et minimum, calculés sur les temps de frame réels.
- Capture par **PresentMon** (ETW, aucune injection dans le jeu, compatible avec tous les GPU et anti-triches).
- Le tableau FPS est **réservé au mode performance** : il apparaît pendant une partie avec le bandeau, le système et les températures, et la première capture demande l'**élévation** (une demande UAC par session), ensuite silencieuse.
- La capture tourne dans une copie élevée de l'application et transmet ses données par un canal local au nom unique ; **rien n'est écrit sur le disque**. La session PresentMon est propre à cette capture et s'arrête avec le jeu, la sortie du plein écran, la fermeture du canal ou la fin du processus parent, identifié par son PID et son heure de démarrage.

### 🎨 Thèmes

- **Classique**, **Néon**, **Néon rose** et **Hologramme** : palettes complètes, rayon des panneaux, transparence, épaisseur des liserés. « Néon rose » reprend le rose magenta et le bleu électrique du boîtier.
- Changement à chaud depuis le menu, appliqué immédiatement à l'écran.

### 🗂 Profils

- **Clic droit → Profils** : « Par défaut » est en lecture seule. Il affiche `defaut.png`, livré à côté de `EcranLCD.exe`, et applique un éclairage rouge uniforme. Si `defaut.png` manque, l'application cherche l'ancienne image `image.jpg`.
- **Nouveau profil…** copie les réglages courants dans un profil personnalisé et déverrouille les menus de réglage. Ces profils sont enregistrés sous `HKCU\Software\EcranLCD\Profiles\<nom>`.
- Un clic sur un profil enregistre d'abord les réglages du profil courant s'il est personnalisé, charge le profil choisi et relance l'application.
- Un profil personnalisé est enregistré automatiquement à la fermeture ou via **Enregistrer les réglages actuels**. **Supprimer le profil actuel…** retire ce profil et revient à « Par défaut ». Le nom du profil actif apparaît dans l'infobulle.
- Un profil reprend **tous** les réglages : image et cadrage, tableau, thème, ARGB, alarme, veille, diaporama, capture F7, etc.
- **Réinitialiser les paramètres par défaut…** active « Par défaut » et relance l'application. Les profils personnalisés sont conservés.

### 🌡 Alarme de surchauffe

- Déclenchement si le **CPU, le GPU ou le SSD** reste au-dessus du seuil **pendant 5 secondes continues**. Toute descente sous le seuil avant le déclenchement réinitialise ce délai.
- **Seuil réglable de 60 à 100 °C, séparément pour le CPU, le GPU et le SSD** (95 °C pour le CPU, 85 °C pour le GPU et 70 °C pour le SSD par défaut), et alarme activable / désactivable.
- Bandeau rouge « SURCHAUFFE » sur l'écran LCD + notification Windows demandant d'éteindre l'ordinateur.
- Après déclenchement, le bandeau reste actif dans la bande d'hystérésis et disparaît quand la température redescend **de 2 °C sous le seuil**.
- Fonctionne **24 h / 24**, même écran en veille : elle rallume alors l'écran du boîtier (et celui du PC si la veille les avait éteints).

### 💡 Éclairage ARGB

Tous les réglages sont réunis dans la fenêtre **Éclairage ARGB…** (clic droit sur l'icône) :

- **Mode** : allumé, éteint, ou automatique (**AUTO** : extinction de 21 h à 7 h, rallumage le reste du temps).
- **Couleur** : palette de neuf teintes pures (rouge, orange, ambre, vert, cyan, bleu, violet, rose, blanc) ou sélecteur complet, appliquée à tous les appareils.
- **Couleur par zone** : la fenêtre liste les zones utiles de la carte mère (Cpu, Général, PCH, PCB, Alimentation ; les en-têtes RGB 1 et 2 et le capot E/S, inutilisés sur ce boîtier, sont masqués) et les canaux du GPU (en-tête ARGB, Top Side, ventilateur). Chaque ligne a un bouton « Couleur… » qui applique une teinte à cette seule zone, et le nom de la couleur choisie s'affiche à côté. Une zone sans couleur propre affiche la couleur générale avec la mention « (générale) » ; « Retirer les couleurs de zones » revient à la couleur générale. La couleur générale remplace toutes les couleurs de zones. La dernière couleur choisie est réappliquée au démarrage et au rallumage (« Ne plus imposer de couleur au démarrage » laisse l'éclairage en l'état).
- **Voyant d'activité disque** : une liste déroulante choisit la zone utilisée (par défaut le canal « Top Side » du GPU ; toutes les zones de la carte mère et du GPU sont proposées). Cette zone garde **la couleur choisie au repos**, devient **jaune en lecture**, **rouge en écriture** et **violette lorsque les deux activités ont lieu ensemble**. Une couleur générale ou une couleur propre à la zone suffit pour l'activer. Tous les disques physiques sont surveillés ; seule la zone choisie est réécrite, les autres zones conservent leur couleur. L'option est désactivée par défaut.

L'éclairage est piloté directement par l'application, sans logiciel tiers : **carte mère ASRock Polychrome USB** en HID brut (zones en mode Static, extinction par le mode Off natif, permutation rouge/vert propre au contrôleur) et **GPU ASRock** en I2C via la bibliothèque ADL du pilote AMD (mode Direct pour la couleur globale, Static pour le seul canal « Top Side »). La couleur active est mémorisée avant extinction pour être restaurée au rallumage.

### ⏰ Mise en veille

- Extinction de l'écran du boîtier, de celui du PC, ou des deux, après un délai d'inactivité (1 min à 1 h).
- **Plage horaire** optionnelle (21 h → 7 h par défaut) ou 24 h sur 24 h.
- Un mouvement de souris ou une frappe réveille les écrans.

### 🖼 Image et cadrage

- Clic droit sur l'icône → **Fond d'écran → Choisir une image…**.
- Choix d'un PNG, JPEG, BMP ou GIF (par défaut tous les formats sont visibles, PNG compris) ; choisir une image arrête le diaporama en cours.
- **Fenêtre de cadrage aux proportions exactes de l'écran** : déplacement à la souris, zoom à la molette, validation.
- Le cadrage est mémorisé et réappliqué au démarrage.

### 📸 Capture d'écran F7

- Clic droit → **Capture F7 (cadre 360 × 960)** pour activer ou désactiver la touche.
- F7 affiche un cadre 360 × 960 déplaçable sur tout l'écran (glisser à la souris ou flèches).
- **Entrée** ou un second **F7** capture la zone ; **Échap** annule.
- La capture est enregistrée en PNG dans `Images\Diaporama`. Les flèches ajustent le cadre au pixel près.

### 🎞 Diaporama

- Clic droit → **Fond d'écran → Diaporama d'images…** : dossier (par défaut `Images\Diaporama`), durée par image réglable de 2 s à 1 h, activation immédiate.
- Les images du dossier (JPEG, PNG, BMP, GIF), captures F7 comprises, défilent dans l'ordre naturel des noms : `image2` avant `image10`.
- Le diaporama reprend au démarrage et à la position mémorisée ; une image illisible est ignorée.
- Le cadrage mémorisé de chaque image est respecté ; choisir une image via le menu arrête le diaporama.

### 🖱 Zone de notification

- Menu complet au clic droit, icône d'état (allumée / éteinte).
- **Récapitulatif au survol** : écran, image, diaporama, fréquence, alignement, tableaux, veille, alarme, thème, RGB et démarrage automatique.
- **Démarrage automatique avec Windows** en un clic.
- **Animation de démarrage** : un blob de métal liquide se transforme en crâne futuriste, puis « Bonjour Cédric » apparaît avant le tableau de bord. Le menu permet de rejouer l’animation sur le LCD ou de désactiver son lancement automatique.

---

## Démarrage rapide

1. Téléchargez l'archive Windows x64 depuis la [dernière version](https://github.com/cedricpetite/EcranLCD/releases/latest) et extrayez tous les fichiers.
2. Lancez-le : l'icône apparaît dans la zone de notification.
3. Clic droit → **Fond d'écran → Choisir une image…** pour votre fond d'écran (ou **Disposition des tableaux…** pour tout régler).
4. Clic droit → **Lancer au démarrage de Windows** si vous le souhaitez.

> **Astuce** : laissez la souris sur l'icône une demi-seconde pour voir d'un coup d'œil tous vos réglages.

---

## Configuration

Tout est mémorisé dans **`HKCU\Software\EcranLCD`** :

| Valeur | Rôle |
|---|---|
| `ImagePath`, `Crop_*` | Image choisie et cadrage par fichier ; les anciennes valeurs `CropPath` et `CropRect` restent lisibles |
| `SlideshowFolder`, `SlideshowSeconds`, `SlideshowEnabled`, `SlideshowIndex` | Diaporama : dossier (`Images\Diaporama` par défaut), durée par image, activation et position |
| `CaptureHotkeyEnabled` | Activation de la capture d'écran par F7 |
| `RefreshInterval` | Fréquence d'envoi (secondes) |
| `PanelAlignment`, `VisiblePanels` | Alignement et tableaux affichés (dont `CpuCores`, exclusif ; les tableaux de capteurs avancés sont masqués par défaut) |
| `CpuCoresColumns` | Disposition du tableau Processeurs logiques : 1 ou 2 colonnes |
| `AutoHeightPanels` | Tableaux à hauteur automatique (Réseau, Système par défaut) |
| `PanelOrder` | Ordre des tableaux |
| `PerformanceMode` | Mode performance automatique pendant les parties |
| `Theme` | Thème courant |
| `ProfileName`, `Profiles\<nom>` | Profil actif et copie complète des réglages de chaque profil |
| `MonitorSleepMinutes`, `SleepTarget`, `SleepWindow` | Délai, cible et plage de veille |
| `AlarmEnabled`, `AlarmCpu`, `AlarmGpu`, `AlarmSsd` | Alarme de surchauffe |
| `ArgbMode`, `ArgbOff`, `ArgbColor` | État de l'éclairage et dernière couleur choisie |
| `ArgbZones` | Couleurs propres aux zones (`board:2=FF0000;gpu:6=00FF00`) |
| `DiskActivityLight`, `DiskLightZone` | Activation du voyant d'activité disque et zone utilisée (`gpu:6` par défaut, le « Top Side » du GPU) |
| `Enabled` | Écran LCD allumé / éteint |
| `TaskbarMonitor\Visible`, `TaskbarMonitor\DailyTraffic` | Bandeau système global et trafic réseau cumulé du jour |

Le fichier `%LOCALAPPDATA%\EcranLCD\ecranlcd.log` ne contient que les erreurs, et l'éventuel instantané ARGB vit dans `%LOCALAPPDATA%\EcranLCD\argb-snapshot.json`.

---

## Compilation

Prérequis : Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o App
```

Les DLL de `Lib/` (LibreHardwareMonitor et ses dépendances) et `Tools/PresentMon.exe` (capture des FPS, licence MIT) sont copiés à côté de l'exécutable : ils doivent rester présents dans le dossier de publication. Le binaire publié nécessite le **.NET 10 Desktop Runtime**.

Tests (xUnit) :

```
dotnet test Tests\EcranLCD.Tests.csproj
```

Modes de diagnostic :

```
EcranLCD.exe --preview [image.jpg]   # enregistre une trame PNG sans ouvrir l'écran
EcranLCD.exe --bench                 # mesure le coût du rendu et des relevés
EcranLCD.exe --argb-dump             # liste les appareils ARGB natifs (carte mère et GPU)
EcranLCD.exe --argb-color "#FF8800"  # applique une couleur à tous les appareils
EcranLCD.exe --argb-zone board:2 "#FF0000"  # colore une seule zone (carte mère ou GPU)
EcranLCD.exe --disk-light            # teste le voyant Top Side pendant 15 secondes
```

---

## Structure du projet

```
EcranLCD/
├── Program.cs              # application, rendu, tray, LCD, ARGB et alarme
├── TimeHistory.cs          # historique temporel borné
├── ImageCrop.cs            # validation et persistance du cadrage
├── EcranLCD.csproj
├── app.ico                 # icône de la zone de notification (allumée)
├── app-off.ico             # icône (éteinte)
├── Lib/                    # LibreHardwareMonitor et dépendances explicites
│   └── DEPENDENCIES.md     # versions, empreintes, signatures et limites
├── Tools/
│   ├── PresentMon.exe      # capture des FPS (Intel PresentMon, MIT)
│   └── PresentMon.LICENSE.txt
├── Tests/                  # tests automatisés (xUnit)
├── docs/
│   ├── apercu.png          # capture de l'écran (mode normal)
│   ├── performance.png     # capture du mode performance en jeu
│   ├── processeurs.png     # capture du tableau Processeurs logiques
│   └── disposition.png     # capture de la fenêtre de disposition
├── CHANGELOG.md            # journal des versions
└── README.md
```

---

## Technique

- **Langage** : C# 13 / .NET 10, Windows Forms (tray et menus)
- **Rendu** : GDI+ sur un bitmap 360 × 960, encodage JPEG, composition sur un thread dédié
- **Écran** : port série 9600 8N1 (DTR actif) ; `F0 A5 5A 0F` (numéro de série), `AA BB 64 CC DD` (mode affichage), puis JPEG en continu
- **Capteurs** : LibreHardwareMonitor (PawnIO) pour températures, ventilateurs, puissances, tensions, horloges CPU et mémoire GPU, hotspot, VRAM et santé des SSD ; `Win32_PhysicalMemory` pour les modules mémoire ; `IOCTL_DISK_PERFORMANCE` pour les disques ; `GetSystemTimes` / `GlobalMemoryStatusEx` pour CPU et RAM ; `NtQuerySystemInformation` pour l'usage de chaque processeur logique ; ping ICMP de la passerelle locale pour latence, gigue et pertes ; Core Audio pour le volume et le périphérique de sortie
- **Éclairage** : HID brut pour l'ASRock Polychrome USB (carte mère) et I2C via ADL pour le GPU ASRock
- **FPS** : PresentMon (ETW) lancé par une copie élevée de l'application, CSV transmis par canal nommé local
- **Persistance** : registre utilisateur, aucun fichier de configuration

---

## Sécurité réseau

L'application n'envoie rien sur Internet et ne contacte aucun serveur local : l'éclairage ARGB est piloté directement par le matériel. Le tableau Réseau avancé envoie uniquement des pings ICMP vers la passerelle locale, sur le réseau domestique, et le Wi-Fi est lu localement avec `netsh wlan show interfaces`. Aucun socket Internet n'est ouvert.

Au démarrage, elle vérifie que deux règles de pare-feu bloquent effectivement tout trafic entrant et sortant pour son exécutable (groupe `EcranLCD`, noms suffixés par un identifiant propre à l'installation) : activation du pare-feu sur les profils actifs, sens, action, protocole, profils, ports, adresses, interfaces et chemin sont contrôlés. Les règles sont recréées si nécessaire, sans supprimer celles d'une autre installation ; la création demande l'élévation, puis les règles effectives sont relues avant d'annoncer le blocage. Avant toute copie élevée (règles de pare-feu, capture FPS), l'application vérifie que le dossier d'installation, ses dossiers parents et les binaires chargés ne sont pas modifiables par un compte non fiable. Les helpers sont traités avant `Run()` et avant le chargement de LibreHardwareMonitor. Si aucun port `VID_33C3` n'est identifié, l'application ne devine pas de port série.

---

## Dépannage

- **L'écran reste noir** : vérifiez le câble USB de l'écran et qu'aucune autre application (ex. MARS GAMING) n'occupe le port série. Consultez `ecranlcd.log`.
- **Pas de températures** : installez LibreHardwareMonitor / PawnIO ; sans droits administrateur, certaines lectures peuvent être indisponibles.
- **RGB sans effet** : vérifiez que la carte mère ASRock Polychrome USB (HID 26CE:01A2) et le GPU ASRock sont détectés (diagnostic : `EcranLCD.exe --argb-dump`), et que le pilote AMD (`atiadlxx.dll`) est installé.
- **FPS absent** : le tableau « FPS du jeu » doit être coché dans « Tableaux affichés », le jeu doit être au premier plan en plein écran, et la demande d'élévation (UAC) doit être acceptée au premier lancement. Vérifiez que `PresentMon.exe` est présent à côté de l'exécutable.
- **Démarrage automatique** : l'entrée est dans `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (valeur `EcranLCD`).

---

Projet personnel de [cedricpetite](https://github.com/cedricpetite).
