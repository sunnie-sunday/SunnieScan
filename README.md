<div align="center">
	<img src="images/icon.png" width="64">
	<h1>Sunnie Scan</h1>
	<p><em>Nearby player scanning plugin for Final Fantasy XIV</em></p>
	<a href="https://www.gnu.org/licenses/gpl-3.0"><img src="https://img.shields.io/badge/License-GPLv3-blue.svg" alt="License: GPL v3"></a>
	<a href="https://ai-declaration.md"><img src="https://img.shields.io/badge/䷼%20AI--DECLARATION-assist-fef9c3?labelColor=fef9c3" alt="AI-DECLARATION: assist"></a>
</div>

A simple [Dalamud](https://github.com/goatcorp/Dalamud) development plugin for
Final Fantasy XIV that scans and logs nearby player characters to a JSON file.
To be used as a source with other tools to parse or import that data.

## Install

```
https://repo.echo-unvaulted.net
```

See instructions at https://github.com/sunnie-sunday/DalamudPlugins

## Data policy

This plugin doesn't communicates with any external servers. It doesn't send any
data to *Sunnie Sunday* or the [Echo-Unvaulted](https://echo-unvaulted.net)
project. The entire JSON log that **Sunnie Scan** builds is in Dalamud's local
folder and isn't synced with anyone.

It doesn't use `Account ID` in any way, that's a strict policy for all my tools.

The game data **Sunnie Scan** logs for nearby characters:

| FFXIV / Dalamud                   | Sunnie Scan | Description                        |
| ---                               | ---         | ---                                |
| **Identity**                      |             |                                    |
| `ICharacter.Name`                 | ✅          | The character's name.              |
| `Character.ContentId`             | ⚠️          | The character's permanent ID.      |
| `Character.AccountId`             | —           | The account's ID stalking alts.    |
| **World & Location**              |             |                                    |
| `IPlayerCharacter.HomeWorld`      | ✅          | The character's home world.        |
| `IPlayerCharacter.CurrentWorld`   | ✅          | The world the character is seen.   |
| `IClientState.TerritoryType`      | ✅          | The zone the character is seen.    |
| `IGameObject.Position`            | —           | The character's coordinates.       |
| **Class/Job & Level**             |             |                                    |
| `ICharacter.ClassJob`             | ✅          | The character's current class/job. |
| `ICharacter.Level`                | ✅          | The character's current level.     |
| **Appearance**                    |             |                                    |
| `ICharacter.Customize`            | 👀          | Appearance, stored raw as base64.  |
| `DrawData.EquipmentModelIds`      | —           | Each gear slots appearance.        |
| `ICharacter.CurrentMount`         | —           | The mount the character is riding. |
| **Social**                        |             |                                    |
| `Character.CharacterData.TitleId` | ✅          | The character's used title.        |
| `ICharacter.CompanyTag`           | ✅          | The character's FC tag.            |
| `Character.Battalion`             | —           | The character's Grand Company.     |
| `ICharacter.OnlineStatus`         | —           | The character's status icon.       |
