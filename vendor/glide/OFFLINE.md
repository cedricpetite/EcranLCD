# Glide hors ligne

Cette copie de Glide 1.3.5 est adaptée pour EcranLCD. Elle conserve la licence MIT du projet d’origine, disponible dans `LICENSE`.

## Modifications

- Suppression du module de vérification et d’installation des mises à jour.
- Suppression de la vérification quotidienne, des notifications et des commandes associées.
- Suppression de l’affichage de la version et des contrôles de mise à jour dans le panneau.
- Suppression des textes de mise à jour dans les 18 traductions.
- Désactivation des mises à jour par défaut dans les réglages.
- Navigation limitée aux ressources locales de WebView2.
- Proxy Chromium dirigé vers `127.0.0.1:9`, port local fermé.
- Résolution DNS externe bloquée, avec conservation de `localhost`.
- Réduction du trafic de fond de Chromium.

Le mappage local utilisé par WebView2 désigne uniquement les ressources du panneau. Il ne s’agit pas d’un site Internet.

## Compilation

Les outils requis sont Rust avec la cible MSVC x64, les outils Visual Studio C++ et NSIS.

```sh
cargo test
cargo build --release --bins
makensis -V2 -DVERSION=1.3.5 installer/glide.nsi
```

L’installateur est créé dans `release/`. Les dossiers `target/` et `release/` ne sont pas versionnés dans le dépôt EcranLCD.
