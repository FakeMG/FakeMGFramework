# Localization

Strongly typed localization on top of Unity Localization, with **one source of truth per piece of text: a CSV file**.
Unity's string tables and the C# accessor classes are generated from the CSVs and are never edited by hand.

The framework depends on this module: `IdentitySO` reads its name and description from a table, so every project that
uses FakeMGFramework sets up localization once (see below), even if it ships in one language.

## Setting up a project

1. Install the Unity Localization package (`com.unity.localization`, 1.5 or later).
2. Create the Localization Settings asset (`Edit > Project Settings > Localization`) and keep it with the project's shared
   assets. Turn on `Initialize Synchronously`, because `StringTableReader` reads tables synchronously.
3. Add a Locale for each language with the Locale Generator. Set `Project Locale` to the source language.
4. Give every other locale a `Fallback Locale` metadata entry pointing at the source locale, and turn on `Use Fallback` in
   the String Database settings. Without both, an untranslated cell shows nothing useful in that language instead of the source text.
5. Create one `Identity.loc.csv` in a shared folder, with the header `Key,<source locale>,Comment`. It may start empty;
   the identity inspector and content tools add rows. Columns for the other project locales are added by the sync.
6. For more than one language, let players choose: create a `Language Option Setting SO`, register it with
   `SettingsInstaller.InstallLanguage` in the managers lifetime scope, and add a dropdown row for it to the settings panel.

Unity Localization creates its Addressables groups on its own and marks them read-only: it owns their entries, and the
sync never touches grouping. The one setting worth changing by hand is `Static Content` on the `Localization-Locales`
group, which never changes after release. `FakeMGFramework > Localization > Sync All Tables` then generates every table,
and `Validate All Keys` should report no problems.

Optionally, add a `Settings.loc.csv` next to the Identity table to translate the settings panel (see "Using text").

### Reading text synchronously

Every view reads text synchronously, including right after a language switch, in the same `SelectedLocaleChanged`
handler. That holds only while all of these stay true, so a project should test them (Animals does, in
`LocalizationContentTests` and `LocaleSwitchIntegrationTests`):
- `Initialize Synchronously` is on.
- Every string table collection is preloaded. The sync sets this on each collection it writes.
- The `Localization-*` Addressables groups load from the local load path with `Use UnityWebRequest for Local Asset
  Bundles` off.

## Migrating a project from an older framework version

Older framework versions stored an identity's name and description on the asset. Run an export **before** updating the
submodule; once the fields are gone, Unity drops their values from the assets.
1. On the old version, export every `IdentitySO`'s `_itemName` and `_description` to `Identity.loc.csv` as
   `{id}.name` and `{id}.description` rows, with the asset type in `Comment`. Skip test fixtures. The header holds only the
   source locale; the sync adds the other locale columns. (Animals' export script is in
   `AIAgent/Localization/IdentityTextMigration.md`.)
2. Update the framework, then follow steps 1 to 4 of "Setting up a project". Step 5 is the export. Do step 6 only for
   more than one language.
3. Import the CSV. It syncs on import, or use `Sync All Tables`.
4. Reserialize every `IdentitySO` asset (`AssetDatabase.ForceReserializeAssets`) so the old text leaves the YAML.
5. Update code: `ItemName` is now `DisplayName`, `ConfigureIdentityForEditor(id, icon)` no longer takes text, and tools
   write text with `IdentityTextAuthoring.SetSourceText` (in `FakeMG.Framework.Editor`).
6. Run `Validate All Keys`, then open a few identity assets and check their Display Text section.

## Single-language projects

A project that ships in one language still keeps all of its text in CSVs, with one locale column. It gets the same
benefits: each piece of text is written once, code uses typed accessors, and builds catch missing keys.
- Skip step 6 above. With one locale, Unity selects it on startup and there is nothing to choose.
- Adding a language later needs no code change. Add the locale (steps 3 and 4), add its column to each CSV, and set up
  step 6. Cells left empty show the source text until they are translated.

## How it fits together

```
MainMenu.loc.csv  ──sync──►  Tables/MainMenu*.asset   (Unity string tables: a generated cache)
                  ──sync──►  MainMenuText.g.cs        (typed accessors: MainMenuText.Rename(...))
```

- Saving a `*.loc.csv` syncs it automatically. `FakeMGFramework > Localization > Sync All Tables` re-syncs everything.
- Everything is derived from the CSV's path: `Folder/MainMenu.loc.csv` is the table `MainMenu`, its class is
  `MainMenuText` in the root namespace of the folder's assembly definition, and its Unity tables go to `Folder/Tables/`.
  Moving or renaming the CSV moves the table. No settings asset lists the tables.
- A table that has accessor keys must sit inside an assembly definition with a root namespace. That assembly must
  reference `FakeMG.Localization`.
- Put a CSV next to the code that uses its text, in the feature's `Runtime/Data/Localization/` folder, so its accessor
  class compiles into that feature. A lookup table that many features read (`Identity`, `Settings`) goes in a shared
  folder; it has no accessor class, so it needs no assembly definition.
- A CSV that lacks a column for a project locale gets the empty column added on sync, so adding a locale never needs
  every CSV edited by hand. A column for a locale the project does not have is an error.

## CSV format

```
Key,Params,en,vi,Comment
Rename,,Rename,Đổi tên,Confirm button
DaysAgo,count:int,"{count:plural:{} day ago|{} days ago}",{count} ngày trước,
brick.name,,Brick,Gạch,
```

| Column | Meaning |
| --- | --- |
| `Key` (first) | An **accessor key** is a PascalCase C# identifier named for where the text is used (`DeleteWorldQuestion`, `LoadGameTitle`) and gets a typed method. A **lookup key** is dot-separated, `{id}.{field}` (`brick.name`, `language.label`); data builds it from a stable id, so it gets no method. |
| locale codes | One column per project locale. The **first** is the source language and can never be empty. An empty cell falls back to the source language. |
| `Params` | Optional. The smart-string arguments as `name:type`, comma-separated. They become the method's typed parameters. |
| `Comment` | Optional. Notes for translators. In the Identity table, tools write the asset type of each name row there, so translators know whether a name is an item, a creature or a structure. |

The sync refuses a CSV with any of these errors and logs each one with its spreadsheet line:
- a duplicate, empty or malformed key, or a key that is a C# keyword;
- an empty source-language cell;
- a placeholder in **any** language that is not declared in `Params` (this catches a translator's typo such as `{nmae}`);
- an indexed placeholder such as `{0}`, which breaks when a translation reorders words;
- a locale column that is not a project locale.

## Using text

| Text comes from | Use |
| --- | --- |
| Code | The generated class: `MainMenuText.DeleteWorldQuestion(world.DisplayName)`. A removed key or a wrong argument is a compile error. |
| A fixed prefab label | Add `LocalizedTextLabel` and pick the entry. It updates when the language changes. |
| A field designers set on an asset or prefab | Make it a `LocalizedText` field. The inspector shows a searchable dropdown that turns red when the key is missing, and under it the entry's text in every language. Editing that text writes it to the CSV. Read it with `Resolve()`. |
| An `IdentitySO` name or description | `DisplayName` and `Description` read the `Identity` table under `{id}.name` and `{id}.description`. The identity inspector shows and edits each language's text in place, writing back to the CSV. Tools write through `IdentityTextAuthoring`. A type that shows another asset's text (a shop offer, an equipment definition) overrides them and returns false from `HasOwnDisplayText`. |
| A setting's label, description or option name | `SettingDefinitionSO.Label` and `Description` read the optional `Settings` table under `{settingId}.label` and `{settingId}.description`, and option dropdowns read `{settingId}.{optionId}`. The text on the asset is the source text and the fallback. |

Views that write text from code redraw on `LocalizationSettings.SelectedLocaleChanged`.
`StringTableReader` is the one class that reads Unity's string database. Outside play mode it reads the project locale,
so editor tools and edit mode tests see real text.

## Validation

`FakeMGFramework > Localization > Validate All Keys` and every build check two things and log each problem against its
asset. The build fails on either.
- Each table's CSV is one the sync accepts, and its generated string tables and class still match it. This catches hand
  edits, stale generated files, and CSVs saved with errors.
- Each `LocalizedText` in prefabs and ScriptableObjects points at a key that exists.

Which identities and settings need text is a project decision, so projects check it in their own tests (Animals:
`LocalizationContentTests`).

## Editing text in the inspector

`LocalizedText` fields (including `LocalizedTextLabel`) and identity inspectors edit the CSV cells in place. Edits are
written on the next editor update, or before a script reload, and saving the CSV syncs the table. Tools queue edits to any
cell with `LocTableTextAuthoring.QueueTextEdit` and write them at once with `SavePendingEdits`.
- An edit that would make the sync refuse the table, such as an undeclared or indexed placeholder, is refused in the
  inspector with the same message the sync would log.
- A `LocalizedText` field cannot clear a key's source text, because that would delete the row and the generated method
  code may call. Delete rows in the CSV.
- New keys are added in the CSV, not the inspector.
- The `LocalizedText` drawer is UI Toolkit only, so a custom IMGUI editor that draws a `LocalizedText` field shows nothing
  for it. An inspector plugin that draws with IMGUI hides the editing too: in Animals, vInspector's attributes are disabled
  (`VINSPECTOR_ATTRIBUTES_DISABLED`) so Alchemy draws inspectors.

## Caution
- Adding, removing or renaming an accessor key, or changing its `Params`, regenerates its class, so Unity recompiles.
  Editing text does not.
- Renaming a key breaks the `LocalizedText` references that use it. The validator lists them.
- An identity's text is keyed by its id. Changing an id leaves its text behind under the old key.
- Scenes are not validated. Keep localized labels in prefabs.
