# Dépendances binaires

Les fichiers de ce dossier sont copiés explicitement par `EcranLCD.csproj`. Le wildcard `Lib/*.dll` n’est plus utilisé : ajouter une DLL à la publication demande donc une revue explicite.

| Fichier | Version managée | SHA-256 | Signature Authenticode |
|---|---:|---|---|
| `BlackSharp.Core.dll` | 1.2.5.0 | `33075D09B45B653BA056CA8AF09DB413535BFA5286861CF6253B3AFC77A49C00` | Non signé |
| `DiskInfoToolkit.dll` | 2.2.2.0 | `FF6E1D1451433E6CAA1CDC1D9C38430B5F6AC0CC35D9911030B658173799D0D8` | Non signé |
| `LibreHardwareMonitorLib.dll` | 0.9.6.0 | `A1E04E92BEE92A62BC47B5C4962C90F1DA0E84D28EABBDD4694DD30E7F517B57` | Valide, Rémi Mercier |
| `Mono.Posix.NETStandard.dll` | 1.0.0.0 | `BE0215D90462ADBAE5F03D6E5C3A969C9842A866B013DF7A395769C5C352FA7E` | Valide, Xamarin Inc. |
| `libMonoPosixHelper.dll` | Binaire natif | `B16F77C155A36559A44DA32E17E0BF63D899DB0BB48C6590BC8EBA7BB0FF87A8` | Valide, Xamarin Inc. |
| `MonoPosixHelper.dll` | Binaire natif | `A57141B26D6EA3326B165BDCB15CA2BCD34737370F52358E12FFC8DF41B92C62` | Valide, Xamarin Inc. |

## Dépendances optionnelles de LibreHardwareMonitor

Les métadonnées de `LibreHardwareMonitorLib.dll` référencent aussi `HidSharp 2.6.4.0` et `RAMSPDToolkit-NDD`. Ces assemblys ne sont pas inclus dans `Lib/` ni dans le bundle mono-fichier.

EcranLCD n’active pas les groupes LHM `Memory` et `Controller` qui les utilisent. Les groupes activés sont CPU, GPU, Storage et Motherboard. Ne pas activer ces groupes sans ajouter leurs dépendances, leurs licences et des tests correspondants.

## Signature de l’application

`EcranLCD.exe` n’est pas signé numériquement. La signature de publication nécessite un certificat appartenant au mainteneur ; aucun certificat auto-signé ne doit être substitué à une signature de confiance.

`Tools/PresentMon.exe` est signé par Intel Corporation et sa licence MIT est incluse dans `Tools/PresentMon.LICENSE.txt`.
