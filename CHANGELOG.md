# Journal des modifications

Toutes les évolutions notables d'EcranLCD, de la plus récente à la plus ancienne.
Le format suit [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/).

## [1.22.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.22.0) - 2027-01-02

### Ajouté

- **Glide** : le menu permet de démarrer Glide, de suspendre ou réactiver le curseur animé, de régler sa taille, de piloter le minuteur et d’ouvrir le panneau Glide. Compatible avec les versions installées 1.3.0 à 1.3.5.

## [1.21.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.21.0) - 2026-12-30

### Ajouté

- **Chrome** : option pour demander à Chrome d’effacer son historique local à la fermeture. L’activation exige une confirmation et ne remplace pas une règle existante.

## [1.20.1](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.20.1) - 2026-12-30

### Supprimé

- **Éclairage ARGB** : retrait de la case « Ne plus imposer de couleur au démarrage », utilisée avec OpenRGB.

## [1.20.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.20.0) - 2026-12-30

### Ajouté

- **Favoris de couleur** : le sélecteur commun permet d’ajouter, de nommer, de modifier et de supprimer des teintes. Les favoris suivent le profil et sont réutilisables pour l’éclairage général, les zones et le voyant disque.

## [1.19.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.19.0) - 2026-12-30

### Ajouté

- **Voyant d’activité disque** : **Palette depuis une image…** et **Mélanger** reprennent aussi les teintes de l’image pour la lecture, l’écriture et les deux activités simultanées. Les teintes restent distinctes du repos quand la palette le permet.

## [1.18.2](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.18.2) - 2026-12-30

### Corrigé

- **Palette ARGB depuis une image** : les accents vifs restent présents même sur un fond sombre. Les images douces ou monochromes gardent leurs nuances dominantes.

## [1.18.1](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.18.1) - 2026-12-30

### Corrigé

- **Interface sombre** : les boutons de dialogue désactivés gardent un texte clair et lisible. Le bouton de couleur personnalisée a un nom accessible.

## [1.18.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.18.0) - 2026-12-30

### Modifié

- **Interface sombre** : les fenêtres, champs, boutons, onglets et confirmations adoptent le thème sombre. Les textes peu lisibles sont éclaircis, et leur contraste s’adapte à la couleur des aperçus ARGB.
- **Éclairage ARGB** : le sélecteur sombre permet de choisir une couleur sur la palette ou de saisir les valeurs RVB.

## [1.17.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.17.0) - 2026-12-30

### Modifié

- **Menu de la zone de notification** : affichage sombre du menu et des sous-menus, avec une icône pour chaque entrée principale.

## [1.16.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.16.0) - 2026-12-29

### Ajouté

- **Mode d’alimentation** : le menu de l’icône permet de changer le mode Windows à la volée. Il indique le mode actif et grise ceux que Windows ne propose pas.

## [1.15.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.15.0) - 2026-12-29
### Ajouté
- **Fréquences CPU / GPU** : un tableau optionnel dans la disposition des écrans affiche deux cadrans à aiguille en GHz. Le CPU va de 0 à 5 GHz et le cœur du GPU de 0 à 3,5 GHz, avec les couleurs des températures dans la barre des tâches.


## [1.14.6](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.14.6) - 2026-12-28

### Corrigé

- **Refroidissement** : à la déconnexion, à l’arrêt ou au redémarrage de Windows, EcranLCD rend la main au contrôle automatique avant de se fermer. Le trafic du jour est aussi enregistré.
- **Journal** : les tests automatisés n’écrivent plus dans le journal de l’utilisateur.

## [1.14.5](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.14.5) - 2026-12-28

### Corrigé

- **TrafficMonitor** : le bandeau repasse au premier plan si la barre des tâches le recouvre. Depuis la `v1.14.4`, il pouvait rester caché derrière elle.

## [1.14.4](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.14.4) - 2026-12-28

### Corrigé

- **TrafficMonitor** : le bandeau n’est plus repositionné à chaque tick quand sa position est stable. Il se recale au réaffichage ou si la géométrie, le DPI ou la fenêtre de la barre des tâches changent.

## [1.14.3](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.14.3) - 2026-12-28

### Corrigé

- **Aperçu LCD** : la composition se fait en arrière-plan ; un relevé lent ne bloque plus l’édition de la disposition.
- **Graphique FPS** : la courbe, le nom du jeu et les statistiques sont lus ensemble. Le passage à un autre jeu efface aussi le dernier compteur.
- **Mode jeu** : seule la zone cliente compte pour la détection du plein écran. Les applications courantes hors jeu sont ignorées et chaque profil peut ajouter ses propres exclusions.

## [1.14.2](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.14.2) - 2026-12-28

### Corrigé

- **Températures GPU** : un capteur absent reste indisponible au lieu d’afficher la température d’un autre capteur. Le repli de l’alarme reste disponible.
- **Sauvegarde JSON** : l’import reloge les cadrages de `defaut.png` et `image.jpg` si le dossier d’installation change.
- **Disposition LCD** : un écran désactivé qui déborde ne bloque plus la validation, sauf l’écran 1 lorsqu’il sert de repli.

## [1.14.1](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.14.1) - 2026-12-28

### Corrigé

- **Reconnexion USB** : la détection du LCD ne retient que les périphériques présents et démarrés, même si d’anciens ports COM restent dans le registre.
- **Refroidissement** : à la fermeture ou au changement de profil, EcranLCD attend la réponse des contrôleurs au retour en automatique. Une restauration non confirmée déclenche un avertissement.

## [1.14.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.14.0) - 2026-12-28

### Ajouté

- **Renommer le profil en cours…** : le profil reste actif et conserve ses réglages, sans redémarrage. La commande se trouve entre **Enregistrer** et **Dupliquer**.

## [1.13.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.13.0) - 2026-12-28

### Ajouté

- **Sauvegarde JSON** : export et import des profils personnalisés, du profil actif et de l’option de démarrage avec Windows. Le trafic du jour est exclu. À l’import, seuls les profils de même nom sont remplacés.

## [1.12.1](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.12.1) - 2026-12-28

### Corrigé

- **Captures F7 et diaporama** : le dossier `Diaporama` à côté d’`EcranLCD.exe` reçoit les captures et devient le dossier par défaut du diaporama. Les dossiers personnalisés restent valides.

## [1.12.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.12.0) - 2026-12-28

### Ajouté

- **Dupliquer le profil en cours…** : crée et active une copie des réglages actuels.

### Modifié

- **Menu Profils** : les commandes sont ordonnées ainsi : Nouveau, Enregistrer, Dupliquer, Supprimer.

## [1.11.1](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.11.1) - 2026-12-28

### Corrigé

- **Profils** : les nouveaux profils partent des réglages par défaut. Une erreur pendant le chargement restaure les réglages précédents et le nom du profil actif.
- **Écrans LCD** : la fréquence est partagée entre les trois onglets. Valider conserve l’écran courant et sa durée restante s’il reste actif.
- **Récapitulatif et éditeur** : le survol suit la disposition affichée et inclut « Trafic du jour ». Un clic dans la marge ne bascule plus le premier tableau.

## [1.11.0](https://github.com/cedricpetite/EcranLCD/releases/tag/v1.11.0) - 2026-12-28

### Ajouté

- **Profils** : les réglages suivent le profil actif. « Par défaut » reste en lecture seule et le démarrage avec Windows reste global.
- **Écrans LCD** : trois dispositions de bureau avec rotation et durées réglables, plus une disposition dédiée en jeu. Les aperçus ont la même taille et la liste indique sur quels écrans chaque tableau est coché.
- **Tableaux et éclairage** : largeur de 70 à 100 % et transparence de 0 à 50 %, par pas de 10 %. Une palette ARGB peut être extraite d’une image.

## [1.10.0] - 2026-12-27

### Ajouté

- **Animations de démarrage** : Terminal fantôme, Coffre Zéro et Nœud obscur rejoignent Crâne liquide. Le choix du style lance un aperçu sur le LCD et reste mémorisé.

### Modifié

- **Menu de notification** : les sous-menus et les commandes directes sont regroupés et triés par ordre alphabétique. Quitter reste en bas.
- **Présentation du projet** : captures actualisées, aperçus animés et documentation des réglages de TrafficMonitor et de l’animation.

## [1.9.0] - 2026-12-27

### Ajouté

- **TrafficMonitor** : 30 mesures au choix, réorganisation des colonnes, aperçu en direct et indication de la place disponible sur l’écran principal. Les modes Automatique et Compact conservent les mesures prioritaires si le bandeau complet ne tient pas.
- **Animation de démarrage** : un blob de métal liquide se transforme en crâne futuriste, suivi de « Bonjour Cédric ». L’animation peut être rejouée ou désactivée depuis le menu.

### Corrigé

- **TrafficMonitor** : le bandeau reste sur l’écran principal défini dans Windows, même lorsque la fenêtre active se trouve sur un autre écran.
- **Capture FPS** : la fermeture de la capture libère sa session PresentMon, même si aucune image n’est reçue.

## [1.8.1] - 2026-12-26

### Corrigé

- **Températures dans la barre des tâches** : CPU est affiché à gauche de GPU, dans le même ordre que dans TrafficMonitor.

## [1.8.0] - 2026-12-26

### Ajouté

- **TrafficMonitor** : bandeau dans l’espace libre de la barre de l’écran actif, avec activation et choix de la famille et de la taille de police (Segoe UI gras 9 pt par défaut). Affiche les débits en MB/s, les charges CPU/GPU, la RAM, l’activité des disques et le trafic cumulé du jour, avec colonnes fixes et fond transparent.

### Corrigé

- **TrafficMonitor** : suppression du clignotement lors des clics sur la barre des tâches, alignement de GPU et HDD et centrage du trafic total.

## [1.7.0] - 2026-12-26

### Ajouté

- **Températures dans la barre des tâches** : CPU Package du Core i5-14600K en vert et cœur de la Radeon RX 9060 XT en bleu. Les deux icônes affichent les mêmes mesures que le tableau Températures.
- **Refroidissement** : menu de réglage indépendant du ventilateur général, de la pompe et de la Radeon RX 9060 XT, avec choix automatique ou manuel et retour automatique en cas de défaut de mesure ou de température excessive.

### Corrigé

- **Alarme de surchauffe** : une notification signale les capteurs indisponibles ou les relevés périmés, même si le rendu est bloqué.
- **Image et profils** : chaque image conserve son cadrage et les anciens réglages restent lisibles. Un changement de profil préserve le port série et la qualité JPEG du lancement.
- **FPS** : la demande UAC ne bloque plus l'interface. La capture attend les dernières lignes de PresentMon avant une éventuelle reprise, lit les champs CSV cités et ignore les temps de trame invalides.
- **Capteurs GPU** : la température du cœur est désormais publiée dans `GpuCoreTemp`. Chaque carte utilise un instantané indépendant et le GPU au cœur le plus chaud alimente l'affichage et l'alarme, sans reprise des valeurs d'une autre carte.
- **Mesures périmées** : une panne de lecture efface désormais toutes les propriétés CPU, carte mère et GPU, pas seulement les températures et l'alarme.
- **Initialisation LHM** : un échec transitoire est retesté après 30 secondes au lieu de désactiver les capteurs pour toute la session.
- **Copie des profils** : les valeurs `REG_EXPAND_SZ` sont copiées sans expansion et la destination est restaurée si l’écriture échoue.
- **Couleurs ARGB par zone** : elles sont conservées tant que la couleur générale n’a pas été appliquée avec succès. Un échec sur un seul appareil n’est plus enregistré comme un succès global.
- **Disposition des tableaux** : ordre, visibilité, hauteur, alignement, intervalle et recalcul sont publiés dans une même section critique, sans mélange ancien/nouvel état pendant le rendu.
- **Processus et composition** : le relevé des processus tourne sur un worker single-flight et les hauteurs de panneaux sont calculées une fois par composition au lieu d’être recalculées à chaque position.
- **Réseau** : une erreur d’énumération invalide l’interface et l’historique ; une interface en erreur repart de zéro au lieu de réutiliser ses anciens compteurs.
- **Ressources** : les nettoyages ADL, rendu et voyant disque sont isolés pour qu’une exception n’empêche pas les libérations suivantes. Le journal est sérialisé entre threads.
- **Entrées bornées** : intervalle de rafraîchissement et délai de veille sont limités à des valeurs finies sûres, y compris après corruption du registre.
- **Capture F7** : le callback reste enraciné tant que Windows n’a pas confirmé la désinstallation du crochet.
- **Build et tests** : la CI vérifie Release, l’analyse renforcée, une couverture non vide et le format. Les tests à état partagé sont sérialisés et ne suppriment plus la racine registre commune.
- **Version** : les binaires portent désormais la version du projet. Les helpers de formulaire et les déclarations Windows dupliquées sont mutualisés.
- **Structure et dépendances** : `TimeHistory` et `ImageCrop` sont isolés dans leurs fichiers. Les DLL sont incluses par liste explicite et leurs empreintes, signatures et dépendances optionnelles sont documentées dans `Lib/DEPENDENCIES.md`.
- **Port série** : l'application ne choisit plus un port arbitraire si l'écran `VID_33C3` est introuvable.
- **Pare-feu** : les scopes, interfaces et l'état du pare-feu sur les profils actifs sont vérifiés. Les règles portent un identifiant propre à chaque installation et la migration ne supprime que les anciennes règles du même chemin.
- **Capture FPS** : chaque capture utilise une session PresentMon unique, sans arrêt global des autres sessions. Le parent est identifié par PID et heure de démarrage, et le helper suivi est arrêté à la fermeture du canal ou sur demande d'arrêt.
- **Élévation** : les helpers sont dispatchés avant `Run()` et le contrôle ACL précède le chargement de LibreHardwareMonitor.

## [1.6.3] - 2026-12-26

### Modifié

- **Profil « Par défaut »** : les réglages d'origine sont en lecture seule. La personnalisation passe par un profil nommé. La réinitialisation rétablit l'image `defaut.png` et l'éclairage ARGB rouge uniforme.
- **Archive Windows x64** : `defaut.png` est livré à côté de l'exécutable.

### Corrigé

- **FPS** : la capture peut reprendre immédiatement après un arrêt demandé. Une déconnexion inattendue respecte le délai de reprise et une ancienne instance ne peut pas se connecter au canal suivant.
- **Profils personnalisés** : si une écriture échoue au chargement, les réglages actifs déjà modifiés sont restaurés.
- **Réseau avancé** : les réponses tardives de l'ancienne passerelle sont ignorées après un changement de réseau.

## [1.6.2] - 2026-12-26

### Corrigé

- **Arrêt borné** : la fermeture attend les threads de rendu, d'écran LCD et du voyant disque avec un délai maximal. Les E/S bloquées sont interrompues par libération des handles, et le nettoyage se poursuit en arrière-plan si nécessaire.
- **Alarme de surchauffe** : la configuration, les températures et l'état de l'alarme sont protégés par un même verrou. Une lecture en échec ou une mesure de plus de 5 s efface l'alarme et redémarre le délai continu.
- **Profils** : la réinitialisation des réglages n'écrase plus le profil « Par défaut » lors de la sortie qui suit.
- **Sécurité** : les copies élevées (règles de pare-feu, capture FPS) vérifient avant chargement que le dossier d'installation, ses parents et les binaires ne sont pas modifiables par un compte non fiable. Les règles de pare-feu sont contrôlées sur leurs propriétés effectives et leur création échoue si la relecture ne confirme pas le blocage.

## [1.6.1] - 2026-12-25

### Modifié

- **Tableau FPS du jeu** : le grand nombre de FPS reste sur une seule ligne en mode performance ; sa taille s'ajuste pour occuper au plus la largeur de l'écran au lieu de déborder caractère par caractère.
- **Tableau Ventilateurs** : la ligne CPU est retirée ; la pompe et le boîtier lisaient des canaux inversés et affichent désormais les bonnes vitesses (canaux 2 et 3 échangés).
- **Choix de l'image remis dans le menu** : « Choisir une image… » est de retour dans « Fond d'écran » et retiré de « Disposition des tableaux… », avec « Recharger l'image » supprimé. Le filtre propose d'abord toutes les images (PNG, JPEG, BMP, GIF), PNG compris, et non plus les seuls JPEG.
- **Noms des zones ARGB** : les zones de la carte mère affichées s'appellent Cpu, Général, PCH, PCB et Alimentation (les autres zones restent inchangées).
- **Listes de zones ARGB allégées** : les en-têtes RGB 1 et 2 et le capot E/S, inutilisés sur ce boîtier, sont masqués dans la liste des zones et dans le choix de zone du voyant disque.
- **Zone du voyant d'activité disque au choix** : la fenêtre Éclairage ARGB propose une liste déroulante de toutes les zones (carte mère et GPU) pour le voyant disque, mémorisée dans `DiskLightZone` (`gpu:6`, « Top Side », par défaut). La couleur de repos suit la couleur propre à la zone si elle existe, sinon la couleur générale.
- **Fenêtre Éclairage ARGB** : toutes les zones de la carte mère et du GPU sont listées en permanence, sans ascenseur, chacune avec un bouton « Couleur… » et le nom de la couleur choisie à côté (nom de la palette le plus proche pour une teinte personnalisée). Une zone sans couleur propre affiche la couleur générale avec la mention « (générale) ».

### Corrigé

- **Capteurs et réseau** : la température SSD suit le relevé courant au lieu de conserver son maximum historique ; le lissage réseau sur 2 s ne compte plus un delta hors fenêtre. Le tableau Réseau avancé réinitialise ses mesures au changement d'interface ou de passerelle, et son ping ICMP passe par WMI pour rester compatible avec les règles pare-feu de l'application. Le timeout de `netsh` interrompt désormais réellement un processus Wi-Fi bloqué.
- **Capture FPS** : PresentMon et le mode performance s'arrêtent quand le jeu est fermé ou quitte le premier plan. `SnippingTool` n'est plus détecté comme un jeu.
- **Éclairage ARGB** : le voyant disque accepte une couleur propre à sa zone sans couleur générale, redémarre après un échec ARGB si l'état précédent le permet, et ne peut plus être interrompu par le bouton de couleur personnalisé pendant une opération. La case « Ne plus imposer de couleur au démarrage » tient aussi compte des couleurs de zones.
- **Ressources et affichage** : handles disques, processus, objets WMI, `ToolTip` et `StringFormat` sont désormais libérés. Le compteur de SSD supplémentaires n'écrase plus l'en-tête des erreurs.
- **Arrêts et thème** : les threads de rendu, LCD et voyant disque sont joints avant la libération des ressources. Les attentes LCD et voyant sont interruptibles, les callbacks UI tardifs sont ignorés pendant la sortie, et le changement de thème attend la fin de la trame en cours.
- **Disques et alarme** : chaque disque utilise son propre horodatage de dernière lecture valide ; les lectures courtes et remises à zéro de compteurs sont rejetées. L'alarme exige cinq secondes continues au-dessus du seuil avant le premier déclenchement, puis conserve l'épisode jusqu'à 2 °C sous le seuil.
- **Nettoyage** : suppression de `GlobalKeyHook.IsInstalled`, de `PolychromeProtocol.Commit` et des données mémoire inutilisées `Manufacturer` / `PartNumber`, sans changement de comportement.
- **Réglages ARGB après un changement de profil** : la couleur, les couleurs de zones et l'extinction du profil chargé sont réappliquées au redémarrage, même en mode « Allumé » (le comportement du démarrage normal ne change pas).

## [1.6.0] - 2026-12-22

### Ajouté

- **Thème « Néon rose »** : nouvelle palette rose magenta et bleu électrique inspirée de l'éclairage du boîtier, avec liserés magenta et accents bleus, violets et cyan.
- **Réinitialisation des réglages** : « Profils → Réinitialiser les paramètres par défaut… » remet les réglages actifs à leurs valeurs d'origine après confirmation et relance l'application ; les profils enregistrés sont conservés.
- **Menu Fond d'écran** : « Choisir une image… » et « Diaporama d'images… » sont regroupés dans le sous-menu « Fond d'écran » du menu de l'icône.
- **Profils de réglages** : sous-menu « Profils » avec le profil « Par défaut » et tous les profils créés (`HKCU\Software\EcranLCD\Profiles\<nom>`). Chaque profil copie l'ensemble des valeurs du registre ; un clic enregistre le profil courant, charge le profil choisi et relance l'application. « Enregistrer les réglages actuels », « Nouveau profil… » et « Supprimer le profil actuel… » gèrent les profils ; le profil actif (`ProfileName`) est sauvegardé à la sortie et affiché dans l'infobulle.
- **Capture d'écran F7** : option de menu « Capture F7 (cadre 360 × 960) » (`CaptureHotkeyEnabled`). F7 affiche un cadre 360 × 960 semi-transparent, déplaçable à la souris ou aux flèches ; Entrée ou un second F7 capture la zone en PNG dans `Images\Diaporama`, Échap annule. Le dossier par défaut du diaporama devient `Images\Diaporama`, si bien que les captures défilent dès que le diaporama est activé.
- **Diaporama de dossier images** : la fenêtre « Diaporama d'images… » choisit un dossier, une durée par image réglable de 2 s à 1 h et active le défilement. Les images (JPEG, PNG, BMP, GIF) sont triées naturellement (`image2` avant `image10`), chaque image garde son cadrage mémorisé, une image illisible est ignorée et la position est reprise au démarrage (`SlideshowFolder`, `SlideshowSeconds`, `SlideshowEnabled`, `SlideshowIndex`).
- **ARGB par zone** : la fenêtre Éclairage ARGB propose une liste des zones de la carte mère (en-têtes RGB/ARGB, PCH, capot E/S, PCB, audio) et des canaux du GPU (en-tête ARGB, Top Side, ventilateur). Une couleur peut être appliquée à une seule zone sans modifier les autres. Les couleurs de zones sont mémorisées dans `ArgbZones`, le voyant disque utilise la couleur du Top Side, et la couleur générale efface ces réglages. Nouvelle option de diagnostic `--argb-zone board:2 #FF0000`.
- **Sept tableaux de capteurs avancés** : **Ventilateurs** (CPU, pompe, boîtier, GPU en tr/min), **Alimentation** (puissances CPU/GPU, consommation totale estimée, tensions), **GPU avancé** (hotspot, mémoire, VRM, ventilateur, charge, fréquences, VRAM), **SSD** (température, usure, heures, erreurs SMART), **Mémoire** (occupation, modules, type, fréquence, emplacements), **Réseau avancé** (interface, IP locale, passerelle, Wi-Fi, latence, gigue, pertes par ping de la passerelle locale) et **Audio** (périphérique de sortie, volume, sourdine).
  Les sept tableaux sont décochés par défaut pour préserver la hauteur d'affichage ; ils s'activent individuellement dans la fenêtre « Disposition des tableaux ». Les relevés matériels passent par LibreHardwareMonitor (carte mère SuperIO activée), WMI pour la mémoire, un ping ICMP limité à la passerelle locale pour le réseau et Core Audio pour le son. Aucun trafic Internet n'est généré.
  Ajout de tests xUnit sur les valeurs par défaut, les étiquettes de ventilateurs, l'estimation de puissance, les types de mémoire et le calcul latence/gigue/pertes.
- **Éclairage ARGB natif** : OpenRGB est entièrement retiré ; la carte mère ASRock Polychrome USB est pilotée en HID brut (couleur, extinction, restauration) et le GPU ASRock en I2C via la bibliothèque ADL du pilote AMD, y compris le voyant disque « Top Side ». Aucun serveur ni logiciel tiers n'est nécessaire.
- **Voyant d'activité disque sur le GPU** : la zone latérale « Top Side » des GPU ASRock compatibles indique l'activité des disques, avec la couleur sélectionnée au repos, du jaune en lecture, du rouge en écriture et du violet pour les deux. Relevé toutes les 50 ms sur tous les disques physiques et commande I2C dédiée au seul canal « Top Side » pour ne modifier que cette zone. Option mémorisée dans `DiskActivityLight`, désactivée par défaut.
- **Tableau « Processeurs logiques »** : courbe 0-100 % sur 60 s pour chaque processeur logique (20 sur ce PC), avec taux courant et moyenne, sur toute la hauteur de l'écran. Le tableau est exclusif : le sélectionner décoche tous les autres tableaux, et cocher un autre tableau le décoche automatiquement. Il reste affiché pendant les parties même en mode performance ; les courbes sont mesurées via `NtQuerySystemInformation`.
- **Disposition des processeurs logiques au choix** : une liste déroulante dans la fenêtre de disposition permet d'afficher les courbes en **1 colonne × 20 lignes** (par défaut) ou **2 colonnes × 10 lignes** ; le choix est appliqué à l'aperçu en direct, à l'écran LCD et mémorisé dans `CpuCoresColumns`.
- **Hauteur automatique par tableau** : dans la fenêtre de disposition, une case **Auto** à côté de Réseau et de Système active ou désactive l'étirement automatique de chaque tableau (activé par défaut, mémorisé dans `AutoHeightPanels`). L'aperçu et l'écran LCD respectent le réglage ; sans hauteur automatique, le tableau garde sa taille naturelle et la pile reste alignée en haut ou en bas.

### Supprimé

- **Dépendance à OpenRGB** : client SDK réseau (port 6742), démarrage automatique d'OpenRGB, bouton « Ouvrir OpenRGB », recherche de l'exécutable et tests associés sont supprimés.
- **Zones PCB et PCH du voyant disque** : ces deux choix sont retirés après des essais ayant montré des sauts intermittents du boîtier et du water cooling sur la B660 Steel Legend, avec les deux méthodes de mise à jour et à cadence réduite. Seul le « Top Side » GPU, stable, est conservé.
- **Zones ARGB et inversion des couleurs** : la fenêtre de calibration par zone, l'option « Inverser rouge et vert » et tout le code de permutation associé sont retirés. Les anciennes valeurs `ArgbSwapRedGreen` et `ArgbSwapZones` ne sont plus utilisées ; le RGSwap matériel du contrôleur reste géré par le pilote natif.

### Corrigé

- **Couleurs ARGB aléatoires sur l'ASRock Polychrome USB** : EcranLCD n'utilise plus le mode Direct non supporté par ce contrôleur. La carte mère passe en **Static avant l'envoi des couleurs**, s'éteint avec son mode Off natif et est restaurée sans repasser par Direct. Le RGSwap matériel n'est plus doublé par les inversions globale ou par zone d'EcranLCD ; la carte graphique conserve le mode Direct. Validé sur la B660 Steel Legend en rouge, vert, extinction et rallumage.
- **Fenêtres en double** : une même fenêtre ne peut plus être ouverte plusieurs fois (Disposition des tableaux, Éclairage ARGB, cadrage d'image) ; un nouveau clic ramène au premier plan celle qui est déjà ouverte.

## [1.5.0] - 2026-12-19

### Modifié

- **Tableau FPS** : le nombre d'images par seconde s'affiche en grand, en jaune translucide, au centre du graphique - l'échelle chiffrée en haut à droite est retirée.

### Corrigé

- **Accès concurrents** : initialisation des trames, caches GDI+ et historique FPS protégés ; l’aperçu de disposition ne peut plus modifier la disposition globale pendant un rendu LCD.
- **Tableau FPS au-delà de 200** : l’échelle du graphique s’agrandit automatiquement par pas de 50 FPS (au lieu de rester fixe à 200) et la courbe est bornée au panneau - plus de graphique qui déborde du tableau.

## [1.4.0] - 2026-12-19

### Ajouté

- **Inversion rouge/vert par zone ARGB** : la fenêtre « Zones ARGB… » liste les zones de chaque appareil (PCH, PCB, en-têtes adressables…) ; les zones cochées reçoivent rouge et vert inversés à chaque application de couleur, avec un bouton « Tester en rouge » pour vérifier immédiatement sur le boîtier. Réglage mémorisé (`ArgbSwapZones`), utile quand seules certaines zones d'une carte mère ont les canaux permutés.
- **Aperçu en direct** de l'écran LCD dans la fenêtre de disposition : la trame réellement rendue (valeurs FPS, CPU, températures, mode performance compris) est affichée en miniature et rafraîchie en continu.
- **Tests automatisés** (xUnit, `Tests/`) couvrant le cadrage d'image (lecture, bornage, refus des valeurs invalides), le protocole OpenRGB (lecture binaire, textes, couleurs), l'historique glissant, la mémorisation des modes ARGB, les thèmes et le formatage des tailles.
- **Nouveau tableau « Processus »** : les trois applications les plus gourmandes en CPU, avec pourcentage CPU et mémoire (relevé une fois par seconde).
- **Débit disque** lecture/écriture affiché dans le tableau Système (compteurs IOCTL_DISK_PERFORMANCE déjà ouverts).
- **VRAM utilisée/totale** affichée dans le tableau Matériel (ex. « 2,0/16 Go »).
- **Alerte d'espace disque faible** : l'espace libre d'un disque passe en rouge sous 10 % ou 5 Go.
- **Statistiques FPS avancées** : moyenne, 1 % low, 0,1 % low et minimum de la partie en cours, affichés sous le graphique du tableau FPS et calculés sur les temps de frame réels (percentiles), remis à zéro à chaque nouveau jeu.
- **Fenêtre de disposition des tableaux** : aperçu à l'échelle de l'écran LCD, réorganisation par glisser-déposer, activation/désactivation d'un clic ; l'horloge élastique est représentée et la validation est bloquée si la pile dépasse l'écran. L'ordre est mémorisé (`PanelOrder`).
- **Mode performance en jeu** : pendant une partie, les tableaux Horloge, Disques, Réseau, Matériel et Mise en veille sont masqués automatiquement et un bandeau « MODE PERFORMANCE ACTIVE » s'affiche au-dessus des FPS, du système et des températures ; la configuration normale revient à la fermeture du jeu (réglage dans le menu, actif par défaut).

### Modifié

- **Réglages ARGB regroupés dans une fenêtre** : mode (allumé / éteint / automatique), palette de couleurs, couleur personnalisée, « ne plus imposer de couleur », inversion rouge/vert, zones ARGB et ouverture d'OpenRGB - tout au même endroit, au lieu des sous-menus de la zone de notification. Les changements s'appliquent immédiatement et la fenêtre reflète l'état réel.
- **Menu allégé** : les entrées « Tableaux affichés », « Alignement des tableaux », « Fréquence de rafraîchissement », « Choisir une image… » et « Recharger l'image » sont réunies dans la fenêtre de disposition des tableaux (avec l'ordre et l'aperçu en direct).
- **Fenêtre de disposition repensée** : la liste de tous les tableaux (avec cases à cocher) est à gauche, l'aperçu de l'écran ne montre que les tableaux cochés et permet de les réordonner par glisser, et l'aperçu en direct reste à droite. Un tableau décoché descend en fin de liste ; plus aucun bloc ne déborde de l'aperçu.
- **FPS plus réactif et stable** : la valeur affichée est un FPS glissant sur la dernière seconde, calculé à partir des temps de frame réels (et non de l'arrivée des données, livrées par paquets) : plus de fausses chutes quand le jeu est fluide. Mise à jour à la cadence de rafraîchissement (10 fois par seconde en jeu).
- **Cadence accélérée en jeu** : pendant une partie, l'écran est rafraîchi toutes les 100 ms (graphiques FPS et système fluides) ; la fréquence choisie revient à la sortie du mode performance. Une image inchangée n'est plus renvoyée à l'écran LCD.
- **Le tableau FPS est réservé au mode performance** : il n'est plus un tableau séparé du menu et ne s'affiche qu'avec le bandeau, le système et les températures pendant une partie.
- **Remplissage de l'écran** : quand la pile n'occupe pas toute la hauteur, les tableaux à graphique (Réseau, FPS, Système) s'étirent pour l'occuper entièrement ; leurs graphiques grandissent d'autant.
- **Mode performance** : les tableaux FPS et Système s'étirent pour remplir l'écran pendant une partie (le bandeau et les températures gardent leur taille) ; leurs graphiques grandissent d'autant.
- **Courbe réseau colorée** selon le débit : la teinte évolue progressivement jusqu'à 100 Mo/s en réception et 150 Mo/s en émission.

### Corrigé

- **Couleurs ARGB intermittentes** : l'application attend désormais que l'appareil soit réellement passé en mode « Direct » avant d'envoyer les couleurs (au lieu de 80 ms fixes) - les couleurs ne se perdent plus et l'effet interne de la carte ne réapparaît plus par hasard. Chaque application est journalisée (appareil, mode, nombre de LED).
- **Horloge en ordre personnalisé** : elle se place désormais à sa position réelle dans la pile (plus de chevauchement avec le tableau précédent).
- **Reprise de la capture FPS** : après un arrêt inattendu, le délai de réessai est raccourci (2 min) et il est annulé dès qu'un nouveau jeu est lancé ; PresentMon est relancé jusqu'à trois fois tant qu'aucune donnée n'est arrivée (quel que soit son code de sortie), les captures orphelines d'une session précédente sont nettoyées, et tout le cycle est journalisé.
- **Débits réseau surestimés** : la même carte réseau était comptée plusieurs fois (une entrée par couche de filtres : WFP, Npcap, QoS…), ce qui multipliait les débits par 5 ou 6. Chaque carte n'est plus comptée qu'une fois, les mesures sont lissées sur 2 secondes et une interface qui apparaît ou disparaît ne fausse plus le total.

## [1.3.0] - 2026-12-17

### Modifié

- **Capture des FPS** : elle démarre dès l'activation du tableau dans le menu (l'autorisation est demandée à ce moment-là plutôt qu'en plein jeu), son état est journalisé dans `ecranlcd.log`, et le tableau indique « capture inactive » quand le flux n'est pas connecté.
- **Le tableau FPS ne s'affiche que pendant une partie** : il apparaît au lancement d'un jeu plein écran, reste visible tant que le jeu tourne et disparaît à sa fermeture ; le graphique est réinitialisé pour chaque nouveau jeu.
- **Courbe des FPS colorée** selon le nombre d'images par seconde : verte (≥ 60), ambre (30 à 60), rouge (< 30), et valeur affichée de la même couleur.

## [1.2.0] - 2026-12-17

### Ajouté

- **Tableau « FPS du jeu »** : images par seconde du jeu au premier plan, avec la courbe des 60 dernières secondes.
  Capture par PresentMon (ETW, sans injection dans le jeu), lancée par une copie élevée de l'application et transmise par un canal local - rien n'est écrit sur le disque. Le tableau est masqué par défaut et une seule demande UAC a lieu par session.
- **Règles de pare-feu** bloquant tout trafic entrant et sortant de l'application, créées automatiquement et vérifiées à chaque démarrage.
- **Couleur ARGB mémorisée** : la dernière couleur choisie est réappliquée au démarrage et au rallumage, avec l'option « Ne plus imposer de couleur » pour rendre la main à OpenRGB.
- **Coches dans le menu Couleur** : la teinte active (ou l'entrée personnalisée) et l'option « Ne plus imposer de couleur » indiquent leur état.

### Modifié

- **Horloge élastique** : elle se réduit automatiquement pour que tous les autres tableaux visibles tiennent dans l'écran.
- **Seuils d'alarme par défaut** : CPU 95 °C, GPU 85 °C, SSD 70 °C.

## [1.1.0] - 2026-12-15

Deuxième version publique : couleurs ARGB et alarme affinée.

### Ajouté

- **Couleur ARGB** : palette de neuf teintes pures (rouge, orange, ambre, vert, cyan, bleu, violet, rose, blanc) ou sélecteur de couleur complet, appliquée à tous les appareils.
- **Correction rouge/vert** optionnelle pour les cartes mères dont les canaux sont inversés (les autres appareils ne sont pas touchés).
- **Seuils d'alarme distincts** pour le CPU, le GPU et le SSD (60 à 100 °C chacun).

## [1.0.0] - 2026-12-15

Première version publique d'EcranLCD.

### Ajouté

- Affichage en continu sur l'écran LCD 360 × 960 du boîtier, avec 7 tableaux superposés : horloge, disques, réseau, système, températures, veille et matériel.
- 3 thèmes complets : Classique, Néon, Hologramme.
- Alarme de surchauffe configurable (seuil de 60 à 100 °C, déclenchement après 5 s de dépassement) active 24 h / 24.
- Éclairage ARGB : RGB ON / RGB OFF / RGB AUTO (extinction de 21 h à 7 h) via OpenRGB.
- Mise en veille des écrans (boîtier / PC / les deux) avec plage horaire optionnelle.
- Menu complet dans la zone de notification et récapitulatif des réglages au survol.
- Cadrage d'image interactif aux proportions de l'écran.
