# Enocean

Bibliothèque C# pour le protocole radio EnOcean (trames ESP3 sur port série, profils EEP), portage de https://github.com/kipe/enocean (Python).

## Stack
- .NET 8 (`net8.0`), solution `enocean.api.sln` ; `System.IO.Ports`, `Microsoft.Extensions.Logging`, Newtonsoft.Json.
- Pas d'API ASP.NET Core, pas de base de données, pas de front Angular à ce jour (malgré le nom de la solution).
- Tests : MSTest 3 sous VSTest (pas Microsoft Testing Platform).

## Layout
- `Enocean.Core/` — bibliothèque : `Packets/` (analyse et construction des trames), `EEps/` (profils, chargés depuis `EEP.xml`), `Communicators/` (port série, files d'envoi et de réception), `CRC8.cs`, `Constants.cs`
- `Enocean.Console/` — démonstrateur : port `COM7` et adresses d'émetteurs codés en dur, matériel EnOcean requis
- `Enocean.Test/` — tests unitaires

## Conventions (only what the code doesn't make obvious)
- Le comportement de référence est celui de la bibliothèque Python d'origine.
- La solution et les csproj référencent `Enocean.core\` alors que le dossier est `Enocean.Core/` : fonctionne sous Windows, casse sur un système de fichiers sensible à la casse (CI Linux).
- Glossaire fonctionnel : `docs/glossary.md`. Nommer le code d'après lui ; tout nouveau terme métier y est ajouté dans la même PR.
- Règles métier rangées par domaine : `docs/domains/<domaine>/regles-metier.md` (index `docs/domains/README.md`).
- Tests : conserver MSTest dans `Enocean.Test`.
- Branches et commits : `.factory/conventions.env` (`fx conventions`), une tâche par commit.

## Commands (always through fx)
`fx run test` · `fx run test-one --filter "FullyQualifiedName~Classe"` · `fx run lint` · `fx run format-check` · `fx run build` · `fx gate`

## Known red
État au 2026-12-22, avant toute modification (`fx gate` échoue donc) ; build Release et tests (39/39) verts :
- `format-check` : espaces blancs dans `Enocean.Test` (`PacketTest`, `TeachInTest`, `TemperatureSensorTestcs`, `UtilTest`) et `Enocean.Console/Program.cs`. Corrigeable par `fx run format`.
- `lint` : 8 avertissements de nullabilité traités en erreurs — `EEP.cs:400`, `EEPDiscover.cs:14,34`, `Material.cs:9,13,14`, `Program.cs:18`, `CommunicatorTest.cs:118`.
- Écarts d'architecture : `.factory/arch-check.md`.

## Compact instructions
Keep: active work item ID, current task, failing test names and error lines, decisions taken. Drop: file contents, passing logs.
