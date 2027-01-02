# EcranLCD

> **Un tableau de bord pour l’écran LCD 360 × 960 de votre boîtier.** Personnalisez les tableaux, affichez les FPS en jeu et suivez votre PC depuis la barre des tâches avec TrafficMonitor. EcranLCD propose aussi quatre animations de démarrage, une alarme de surchauffe et des réglages de refroidissement et d’éclairage ARGB.

[![plateforme](https://img.shields.io/badge/plateforme-Windows%2010%2F11-blue)](https://img.shields.io/badge/plateforme-Windows%2010%2F11-blue)
[![langage](https://img.shields.io/badge/langage-C%23%20%2F%20.NET%2010-512BD4)](https://img.shields.io/badge/langage-C%23%20%2F%20.NET%2010-512BD4)
[![écran](https://img.shields.io/badge/%C3%A9cran-LCD%20360%C3%97960-lightgrey)](https://img.shields.io/badge/%C3%A9cran-LCD%20360%C3%97960-lightgrey)
[![statut](https://img.shields.io/badge/statut-stable-green)](https://img.shields.io/badge/statut-stable-green)
[![version des sources](https://img.shields.io/badge/sources-v1.22.0-blue)](https://github.com/cedricpetite/EcranLCD/tree/v1.22.0)
[![tests](https://github.com/cedricpetite/EcranLCD/actions/workflows/tests.yml/badge.svg)](https://github.com/cedricpetite/EcranLCD/actions/workflows/tests.yml)

---

| Tableau de bord LCD | FPS en jeu | Disposition des écrans | Menu de notification |
|:---:|:---:|:---:|:---:|
| <img src="docs/apercu.png" width="160" alt="Aperçu du tableau de bord sur le LCD"> | <img src="docs/performance.png" width="160" alt="Graphique des FPS et mode performance"> | <img src="docs/disposition.png" width="355" alt="Éditeur des tableaux avec aperçu en direct"> | <img src="docs/menu-notification.png" width="180" alt="Menu trié : sous-menus, commandes directes, puis Quitter"> |

Les aperçus du LCD utilisent des mesures d’exemple. Pour les nouveautés, voir [TrafficMonitor](#trafficmonitor) et les [animations de démarrage](#animations-de-démarrage).

---

## Présentation

EcranLCD est prévu pour le boîtier **MARS GAMING MC-3TCORELCD**. Il remplace l’application d’origine et envoie l’image choisie et les mesures en temps réel à l’écran LCD USB.

L’application tourne dans la **zone de notification**, sans fenêtre principale. Le clic droit ouvre les réglages ; le survol résume la configuration active. Au lancement, l’intro optionnelle se joue sur le LCD du boîtier.

L’écran est détecté automatiquement (VID USB `33C3`). Les profils et leurs réglages sont conservés dans le registre Windows ; seul le trafic réseau du jour reste global.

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

### TrafficMonitor

Le bandeau transparent reste sur la **barre des tâches de l’écran principal Windows**, quelle que soit la fenêtre active. Il peut rester visible lorsque le LCD est éteint. Il se masque en plein écran sur l’écran principal ou quand la place manque.

<img src="docs/trafficmonitor-bandeau.png" width="492" alt="TrafficMonitor dans la barre des tâches, avec débits, charges, fréquences et puissances">

- **Clic droit → TrafficMonitor → Disposition…** : choisissez parmi **30 mesures**, réordonnez-les avec **Monter** et **Descendre** et vérifiez le rendu ainsi que la place disponible avant de valider.
- **Modes Normal, Compact et Automatique** : le mode automatique essaie d’abord la disposition normale, puis la compacte. Si le format compact complet ne tient pas, seules les mesures cochées et marquées **Prioritaire** restent affichées. Si nécessaire, celles en fin de liste sont retirées en premier.
- **Police…** : choisissez la famille et la taille (de 6 à 14 pt). Par défaut : **Segoe UI gras 9 pt**. L’activation, la disposition et la police suivent le profil actif ; le profil « Par défaut » les verrouille.
- **Mesures** : débits réseau (MB/s), trafic cumulé du jour, charges et températures CPU/GPU, fréquences et puissances, température SSD, RAM et VRAM, activité et espace disque, pompe et ventilateurs, latence et pertes vers la passerelle locale, signal Wi-Fi, volume et sourdine. Une mesure indisponible affiche `—`. Le trafic cumulé est compté pendant qu’EcranLCD tourne et repart de zéro chaque jour.
- **FPS** : le compteur reste sur le LCD en mode performance.

<img src="docs/trafficmonitor-disposition.png" width="555" alt="TrafficMonitor : mesure prioritaire cochée, aperçu en direct et largeur disponible">

### 📊 Tableaux superposés

- **Horloge** : heure courante, en grand.
- **Disques** : lettre, nom, espace total / utilisé / libre pour chaque disque fixe ou amovible - l'espace libre passe en rouge quand il devient critique (moins de 10 % ou moins de 5 Go).
- **Réseau** : débits montant et descendant lissés sur 2 secondes, avec les courbes des 60 dernières secondes dont la couleur évolue avec le débit (jusqu'à 100 Mo/s en réception et 150 Mo/s en émission).
- **FPS du jeu** : images par seconde du jeu au premier plan, avec la courbe des 60 dernières secondes et le nombre d'images affiché en grand, en jaune translucide, au centre du graphique - affiché uniquement en mode performance. Le nombre reste sur une seule ligne et sa taille s'ajuste pour occuper la largeur de l'écran.
- **Système** : quatre courbes (CPU, RAM, disque, GPU), les valeurs courantes et le débit disque en lecture/écriture.
- **Processus** : les trois applications les plus gourmandes en CPU, avec leur consommation CPU et leur mémoire.
- **Températures** : CPU, GPU et SSD avec jauges colorées.
- **Fréquences CPU / GPU** : deux cadrans à aiguille en GHz, activables dans la disposition des écrans. CPU : 0 à 5 GHz, GPU : 0 à 3,5 GHz.
- **Ventilateurs** : régime en tr/min de la pompe, du boîtier (régime maximal des ventilateurs de châssis) et du GPU, avec jauges et couleurs. Les vitesses de la pompe et du boîtier sont corrigées (canaux 2 et 3 inversés), et la ligne CPU est retirée.
- **Alimentation** : puissances CPU et GPU, consommation totale estimée (CPU + GPU + 60 W pour le reste), tensions CPU, GPU, +3,3 V, +5 V, +12 V et +3 V veille lorsqu'elles sont disponibles.
- **GPU avancé** : températures cœur, hotspot, mémoire et VRM, ventilateur, charge, fréquences cœur et mémoire, et occupation de la VRAM.
- **SSD** : température, usure (pourcentage utilisé), heures de fonctionnement et erreurs SMART signalées pour chaque disque (trois premiers affichés).
- **Mémoire** : occupation (Go utilisés / total et pourcentage), nombre de modules, capacité, type (DDR4, DDR5…), fréquence configurée, emplacements occupés et timings (non exposés par Windows : « Timings n/d »).
- **Réseau avancé** : interface active, adresse IP locale, passerelle, SSID et signal Wi-Fi le cas échéant, débit du lien, latence, gigue et pertes mesurées par ping ICMP WMI vers la passerelle locale uniquement (aucun trafic Internet). Le ping passe par WMI pour rester compatible avec les règles pare-feu de l'application ; l'historique est réinitialisé quand l'interface ou la passerelle change.
- **Audio** : périphérique de sortie par défaut, volume et sourdine via Core Audio.

- **Mise en veille** : délai restant avant extinction, cible et plage horaire.
- **Matériel** : version de Windows, processeur (vitesse réelle), carte graphique (VRAM utilisée/totale), mémoire.
- **Processeurs logiques** : tableau **plein écran exclusif** affichant une courbe 0-100 % sur les 60 dernières secondes pour chaque processeur logique (20 processeurs logiques sur ce PC), avec le taux courant de chacun et la moyenne globale. L'affichage se choisit dans une liste déroulante de la fenêtre de disposition : **1 colonne × 20 lignes** (par défaut) ou **2 colonnes × 10 lignes**. Le sélectionner décoche les autres tableaux dans l'onglet concerné.

| Capteurs avancés | Processeurs logiques |
|:---:|:---:|
| <img src="docs/capteurs-avances.png" width="180" alt="Sept tableaux de capteurs avancés"> | <img src="docs/processeurs.png" width="180" alt="Activité des processeurs logiques sur deux colonnes"> |

### Refroidissement

- **Clic droit → Refroidissement** : choix indépendant entre **Automatique** et **Vitesse manuelle…** pour le ventilateur général, la pompe et la Radeon RX 9060 XT. Le menu indique les mesures disponibles en pourcentage et en tr/min. En manuel, le curseur et le champ numérique règlent la même consigne.
- Le pilotage utilise les canaux 2 et 3 de la carte ASRock B660 Steel Legend et l’interface ADLX du pilote AMD pour la Radeon. Fermer FanControl avant de passer en manuel : les deux applications ne doivent pas régler les mêmes canaux.
- Lors d’une fermeture ou d’un changement de profil, EcranLCD attend la réponse des contrôleurs au retour en automatique. Si le pilote refuse la restauration, un avertissement s’affiche.
- Les consignes manuelles suivent le profil actif et sont réappliquées au lancement ou au changement de profil. Le profil « Par défaut » verrouille le menu et laisse les canaux en automatique. Les consignes minimales sont de 30 % pour les ventilateurs et de 40 % pour la pompe, avec la plage du pilote. EcranLCD rend la main au contrôleur en cas de température excessive, de retour RPM incohérent, lors d’une fermeture normale ou à la fin de la session Windows (déconnexion, arrêt, redémarrage). Un arrêt brutal du processus ou un pilote bloqué ne permettent pas de garantir cette restauration.

### 🎮 FPS du jeu

- **Clic droit → Mode performance en jeu → Applications ignorées…** : ajoutez les noms des applications plein écran à exclure pour le profil actif. Les navigateurs et lecteurs courants sont déjà ignorés. Une fenêtre maximisée dont la zone cliente ne couvre pas le moniteur ne déclenche pas le mode jeu.
- **Mode performance en jeu** : le LCD bascule sur l'onglet **En jeu** lorsqu'un jeu plein écran passe au premier plan. La rotation des écrans reprend à la fermeture du jeu ou quand il quitte le premier plan. Sans personnalisation, EcranLCD garde l'affichage historique : bandeau performance, FPS, système et températures, ou **Processeurs logiques** si ce tableau est seul affiché au bureau. La cadence accélérée en jeu reste active.

- **Mesure automatique** des images par seconde du jeu au premier plan (fenêtre plein écran) : FPS glissant sur la dernière seconde, rafraîchi à la cadence de l'écran, avec un graphique sur 60 secondes dont l'échelle part de 0-200 FPS et s'agrandit automatiquement par pas de 50 FPS si le jeu dépasse (la courbe reste bornée au panneau).
- **Affichage lié à la partie** : le tableau apparaît quand un jeu plein écran est lancé et disparaît quand il est fermé ou passe au second plan - le graphique repart de zéro à chaque nouveau jeu.
- **Courbe colorée selon les FPS** : verte (≥ 60, fluide), ambre (30 à 60), rouge (< 30, saccadé) - segment par segment - et le nombre d'images par seconde est affiché en grand, en jaune translucide, au centre du graphique.
- **Statistiques de la partie** sous le graphique : moyenne, 1 % low, 0,1 % low et minimum, calculés sur les temps de frame réels.
- Capture par **PresentMon** (ETW, aucune injection dans le jeu, compatible avec tous les GPU et anti-triches).
- Le tableau FPS est **réservé à la disposition En jeu**. La capture démarre si ce tableau est coché et qu'un jeu est détecté. La première capture demande l'**élévation** (une demande UAC par session).
- La capture tourne dans une copie élevée de l’application et transmet ses données par un canal local. Les mesures FPS ne sont pas sauvegardées. La session PresentMon est libérée à la fermeture de la capture, même si aucune image n’a été reçue.

### 🎨 Thèmes

- **Classique**, **Néon**, **Néon rose** et **Hologramme** : palettes complètes, rayon des panneaux, transparence, épaisseur des liserés. « Néon rose » reprend le rose magenta et le bleu électrique du boîtier.
- Changement à chaud depuis le menu, appliqué immédiatement à l'écran.

### 🗂 Profils

- **Clic droit → Profils** : « Par défaut » est en lecture seule et verrouille tous les menus de réglage. Il affiche `defaut.png`, livré à côté de `EcranLCD.exe`, applique un éclairage rouge uniforme et laisse le refroidissement en automatique. Si `defaut.png` manque, l'application cherche l'ancienne image `image.jpg`.
- **Nouveau profil…** crée un profil personnalisé avec les réglages par défaut, puis relance l’application pour l’activer et déverrouiller les menus de réglage. Ces profils sont enregistrés sous `HKCU\Software\EcranLCD\Profiles\<nom>`.
- Un clic sur un profil enregistre d'abord les réglages du profil courant s'il est personnalisé, charge le profil choisi et relance l'application.
- Un profil personnalisé est enregistré automatiquement à la fermeture ou via **Enregistrer le profil en cours…**.
- **Renommer le profil en cours…** change le nom du profil actif en conservant ses réglages, sans redémarrer EcranLCD.
- **Dupliquer le profil en cours…** reprend les réglages du profil actif dans une copie, puis relance l’application pour l’activer.
- **Supprimer le profil en cours…** retire ce profil et revient à « Par défaut ». Le nom du profil actif apparaît dans l'infobulle.
- **Exporter la sauvegarde…** propose `EcranLCD.sauvegarde.json` à côté de l’exécutable. Le fichier contient les profils personnalisés, les derniers réglages du profil actif et l’option de démarrage avec Windows. Il ne contient pas le trafic cumulé du jour.
- **Importer la sauvegarde…** restaure le profil actif et le démarrage avec Windows, remplace les profils de même nom et conserve les autres. Pour transférer les images et leurs cadrages, copiez le dossier `Diaporama` à côté du nouvel exécutable avant l’import. Les images stockées ailleurs doivent être copiées séparément et leurs chemins peuvent être ajustés dans les profils.
- Un profil reprend **tous** les réglages : image et cadrage, tableau, thème, ARGB, alarme, veille, diaporama, capture F7, TrafficMonitor, refroidissement et animation de démarrage. Le lancement avec Windows reste une option globale, indépendante des profils.
- **Réinitialiser les paramètres par défaut…** active « Par défaut » et relance l'application. Les profils personnalisés sont conservés ; le trafic réseau du jour reste global.

### Disposition des écrans

- **Clic droit → Disposition des écrans…** ouvre les onglets **Écran 1**, **Écran 2**, **Écran 3** et **En jeu**. Chaque écran permet de choisir les tableaux, leur ordre, leur alignement, leur largeur et leur transparence, avec aperçu. L’écran 1 correspond au bureau habituel ; les deux autres proposent des dispositions Réseau et Températures modifiables.
- **Activer cet écran** inclut l’écran dans la rotation. Deux écrans cochés ou plus alternent dans l’ordre des onglets ; un seul reste fixe. Si tous sont décochés, l’écran 1 reste affiché sans rotation.
- Une disposition de bureau qui déborde bloque la validation seulement si elle est utilisée. Cela inclut l’écran 1 quand tous les écrans sont décochés.
- **Durée** règle séparément chaque écran de 5 secondes à 2 minutes (15 secondes par défaut). La rotation conserve le fond et le diaporama.
- Le décompte se met en pause pendant une partie ou quand le LCD est éteint. La disposition **En jeu** reste prioritaire si le mode performance est actif. Au retour, le décompte reprend sur le même écran avec son temps restant.
- Le texte conserve ses proportions quand la largeur diminue. À **75 % ou moins**, le **mode compact** réorganise les informations : températures sur une ligne par capteur, débits réseau sous le titre, espace libre et capacité sur une ligne par disque. Les noms longs peuvent être abrégés.
- Tous ces réglages sont mémorisés dans le profil actif. Ils ne modifient ni l'image de fond, ni le diaporama. La transparence ne change ni les textes ni les bordures. Dans **Par défaut**, seul l’écran 1 est actif.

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
- **Favoris** : dans **Choisir une couleur**, sélectionnez une teinte et cliquez sur **Ajouter aux favoris**. Le nom est facultatif. Pour changer un favori, sélectionnez-le, ajustez son nom ou sa couleur, puis cliquez sur **Modifier**. Les mêmes favoris sont disponibles pour l’éclairage général, les zones et le voyant disque du profil. Les favoris sont enregistrés dès l’action ; **Valider** applique la couleur à l’élément choisi.
- **Palette depuis une image…** : choisissez un PNG, JPEG, BMP ou GIF. EcranLCD privilégie les accents vifs, même sur un fond sombre. Sans accent vif, il conserve les nuances dominantes. Il répartit jusqu’à huit teintes au hasard entre les zones ARGB, avec répétition si nécessaire. **Mélanger** réattribue la même palette en changeant chaque zone dès que possible. La palette est mémorisée dans le profil et s’applique au rallumage si l’éclairage est éteint.
- **Couleur par zone** : la fenêtre liste les zones utiles de la carte mère (Cpu, Général, PCH, PCB, Alimentation ; les en-têtes RGB 1 et 2 et le capot E/S, inutilisés sur ce boîtier, sont masqués) et les canaux du GPU (en-tête ARGB, Top Side, ventilateur). Chaque ligne a un bouton « Couleur… » qui applique une teinte à cette seule zone, et le nom de la couleur choisie s'affiche à côté. Une zone sans couleur propre affiche la couleur générale avec la mention « (générale) » ; « Retirer les couleurs de zones » revient à la couleur générale. La couleur générale remplace toutes les couleurs de zones. Les couleurs mémorisées sont réappliquées au démarrage et au rallumage selon le mode ARGB choisi.
- **Voyant d'activité disque** : une liste déroulante choisit la zone utilisée (par défaut le canal « Top Side » du GPU ; toutes les zones de la carte mère et du GPU sont proposées). Cette zone garde **la couleur choisie au repos**. **Palette depuis une image…** et **Mélanger** attribuent aussi les couleurs de **lecture**, d’**écriture** et de **lecture/écriture simultanées**, en privilégiant les teintes distinctes du repos. Les trois boutons colorés restent modifiables manuellement. Sans palette ni réglage manuel, leurs couleurs sont jaune, rouge et violet. Une couleur générale ou une couleur propre à la zone suffit pour l'activer. Tous les disques physiques sont surveillés ; seule la zone choisie est réécrite, les autres zones conservent leur couleur. L'option est désactivée par défaut.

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
- La capture est enregistrée en PNG dans le dossier `Diaporama` à côté d’`EcranLCD.exe`. Les flèches ajustent le cadre au pixel près.

### 🎞 Diaporama

- Clic droit → **Fond d'écran → Diaporama d'images…** : dossier (par défaut `Diaporama` à côté d’`EcranLCD.exe`), durée par image réglable de 2 s à 1 h, activation immédiate.
- Les images du dossier (JPEG, PNG, BMP, GIF), captures F7 comprises, défilent dans l'ordre naturel des noms : `image2` avant `image10`.
- Le diaporama reprend au démarrage et à la position mémorisée ; une image illisible est ignorée.
- Le cadrage mémorisé de chaque image est respecté ; choisir une image via le menu arrête le diaporama.

### 🖱 Zone de notification

- Menu sombre au clic droit, avec une icône pour chaque entrée principale. Les sous-menus et les commandes directes sont regroupés séparément et triés par ordre alphabétique. L’icône de la zone de notification indique l’état du LCD.
- Les fenêtres d’EcranLCD et leurs confirmations utilisent le mode sombre. Les sélecteurs de fichiers et de dossiers de Windows suivent l’apparence de Windows.
- **Récapitulatif au survol** : écran, image, diaporama, fréquence, alignement, tableaux, veille, alarme, thème, RGB et démarrage automatique.
- **Démarrage automatique avec Windows** en un clic.
- **Clic droit → Mode d’alimentation** : choisissez **Utilisation normale**, **Haute performance** ou **Économie d’énergie**. La coche indique le mode Windows actif. Le changement s’applique immédiatement à Windows, quel que soit le profil EcranLCD.
- **Clic droit → Chrome → Effacer l’historique à la fermeture** : règle facultative, commune aux profils Chrome du compte Windows, désactivée par défaut. Après activation ou désactivation, utilisez **Recharger les règles** dans `chrome://policy`. La règle `ClearBrowsingDataOnExitList` ne demande que l’effacement de l’historique de navigation. Chrome applique ses propres règles de priorité et d’autorisation, même si EcranLCD est fermé.
- **Clic droit → Glide** : démarrez [Glide](https://github.com/fr4gout/glide), activez ou suspendez le curseur animé, changez sa taille et lancez ou arrêtez le minuteur de concentration. **Ouvrir le panneau Glide…** donne accès aux matériaux, effets et autres réglages. Le menu utilise Glide installé séparément (1.3.0 à 1.3.5), qui conserve ses propres réglages.

### Animations de démarrage

Chaque intro dure quatre secondes et affiche **« Bonjour Cédric »** avant le retour au tableau de bord. Ouvrez **Animation de démarrage → Style** : le choix est joué immédiatement sur le LCD et mémorisé dans le profil actif. Le même menu permet de rejouer l’intro ou de désactiver son lancement automatique ; le profil « Par défaut » verrouille ces réglages.

<img src="docs/animations-demarrage.png" width="640" alt="Les quatre styles : Crâne liquide, Terminal fantôme, Coffre Zéro et Nœud obscur">

**Aperçus animés :** [Crâne liquide](docs/animation-crane-liquide.gif) · [Terminal fantôme](docs/animation-terminal-fantome.gif) · [Coffre Zéro](docs/animation-coffre-zero.gif) · [Nœud obscur](docs/animation-noeud-obscur.gif)

---

## Démarrage rapide

1. Récupérez les [sources de `v1.22.0`](https://github.com/cedricpetite/EcranLCD/tree/v1.22.0) ou l’[archive Windows x64](https://github.com/cedricpetite/EcranLCD/releases/latest), puis suivez la section [Compilation](#compilation) si vous compilez vous-même.
2. Lancez `EcranLCD.exe` : l’icône apparaît dans la zone de notification. Windows peut la placer sous `^`.
3. Créez un profil personnalisé via **Profils → Nouveau profil…** pour modifier le fond d’écran ou la disposition des tableaux.
4. Réglez **TrafficMonitor** et **Animation de démarrage** depuis le menu. L’option **Lancer au démarrage de Windows** est globale et reste modifiable dans tous les profils.

> **Astuce** : laissez la souris sur l'icône une demi-seconde pour voir d'un coup d'œil tous vos réglages.

---

## Configuration

Tout est mémorisé dans **`HKCU\Software\EcranLCD`** :

| Valeur | Rôle |
|---|---|
| `ImagePath`, `Crop_*` | Image choisie et cadrage par fichier ; les anciennes valeurs `CropPath` et `CropRect` restent lisibles |
| `SlideshowFolder`, `SlideshowSeconds`, `SlideshowEnabled`, `SlideshowIndex` | Diaporama : dossier (`Diaporama` à côté de l’exécutable par défaut), durée par image, activation et position |
| `CaptureHotkeyEnabled` | Activation de la capture d'écran par F7 |
| `RefreshInterval` | Fréquence d'envoi (secondes) |
| `PanelAlignment`, `VisiblePanels` | Alignement et tableaux affichés (dont `CpuCores`, exclusif ; les tableaux de capteurs avancés sont masqués par défaut) |
| `CpuCoresColumns` | Disposition du tableau Processeurs logiques : 1 ou 2 colonnes |
| `AutoHeightPanels` | Tableaux à hauteur automatique (Réseau, Système par défaut) |
| `PanelOrder` | Ordre des tableaux |
| `PanelWidthPercent` | Largeur des tableaux et de leur contenu, de 70 à 100 % (`100` par défaut) |
| `PanelTransparency` | Transparence globale des fonds de tableaux, de 0 à 50 % (`0` par défaut) |
| `GameLayout` | Disposition personnalisée En jeu, enregistrée dans le profil actif |
| `LcdScreens` | Disposition, activation et durée des trois écrans LCD, par profil |
| `PerformanceMode` | Mode performance automatique pendant les parties |
| `Theme` | Thème courant |
| `ProfileName`, `Profiles\<nom>` | Profil actif et réglages enregistrés par profil |
| `MonitorSleepMinutes`, `SleepTarget`, `SleepWindow` | Délai, cible et plage de veille |
| `AlarmEnabled`, `AlarmCpu`, `AlarmGpu`, `AlarmSsd` | Alarme de surchauffe |
| `ArgbMode`, `ArgbOff`, `ArgbColor` | État de l'éclairage et dernière couleur choisie |
| `ArgbZones` | Couleurs propres aux zones (`board:2=FF0000;gpu:6=00FF00`) |
| `ArgbPalette` | Couleurs extraites de la dernière image choisie (`FF0000;00FF00;…`), utilisées par **Mélanger** |
| `ColorFavorites` | Couleurs favorites nommées, communes aux sélecteurs du profil |
| `DiskActivityLight`, `DiskLightZone` | Activation du voyant d'activité disque et zone utilisée (`gpu:6` par défaut, le « Top Side » du GPU) |
| `DiskLightReadColor`, `DiskLightWriteColor`, `DiskLightBothColor` | Couleurs du voyant disque en lecture (`FFFF00` par défaut), écriture (`FF0000`) et lecture/écriture (`8000FF`) |
| `Enabled` | Écran LCD allumé / éteint |
| `StartupEnabled` | Lancement avec Windows, option globale indépendante des profils |
| `CoolingGeneralSpeed`, `CoolingPumpSpeed`, `CoolingRadeonSpeed` | Consignes manuelles de refroidissement par canal (absentes = automatique) |
| `TaskbarMonitor\Visible`, `TaskbarMonitor\FontFamily`, `TaskbarMonitor\FontSizePoints` | Activation et police du bandeau, enregistrées dans le profil actif |
| `TaskbarMonitor\DisplayLayout` | Mesures, ordre, priorités et mode du bandeau, enregistrés dans le profil actif |
| `Stats\DailyTraffic` | Total réseau du jour, commun à tous les profils |
| `StartupAnimation\Enabled`, `StartupAnimation\Style` | Activation et style de l’animation, enregistrés dans le profil actif |

Le fichier `%LOCALAPPDATA%\EcranLCD\ecranlcd.log` contient les diagnostics et les erreurs. L’éventuel instantané ARGB se trouve dans `%LOCALAPPDATA%\EcranLCD\argb-snapshot.json`.

---

## Compilation

Prérequis : Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o bin/publish/win-x64
```

Le binaire publié nécessite le **.NET 10 Desktop Runtime**. Conservez avec `EcranLCD.exe` les cinq autres fichiers du dossier de publication : `defaut.png`, `PresentMon.exe`, `PresentMon.LICENSE.txt`, `libMonoPosixHelper.dll` et `MonoPosixHelper.dll`.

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
├── TaskbarMonitorForm.cs    # bandeau sur la barre des tâches principale
├── TaskbarLayoutForm.cs     # réglages, priorités et aperçu du bandeau
├── TaskbarMetrics.cs        # mesures et réglages de TrafficMonitor
├── StartupAnimation*.cs    # animations et réglages de démarrage
├── CoolingControl.cs       # suivi du refroidissement et contrôle des vitesses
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
├── docs/                    # captures du LCD, des menus et aperçus animés
├── CHANGELOG.md            # journal des versions
└── README.md
```

---

## Technique

- **Langage** : C# / .NET 10, Windows Forms (zone de notification et menus)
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
