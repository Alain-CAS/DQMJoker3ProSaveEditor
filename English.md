# Button guide

## File and General

In selection windows, type to filter. Choose OK or double-click a row. Apply commits the proposed change in memory. Cancel discards that dialog’s proposal and Close exits a viewer. Editable fields in the main window update the current session directly.

* Open save… — Select the exported SaveData file. If it fails to open, check the game edition and make sure you extracted the file from its ZIP.
* Save a copy… — Write the edited save to another path. Also available in General. The original remains active.
* Save — Overwrite the active save. The editor keeps backups in the backup folder. Keep a separate original as well.
* Export decrypted data… — Write the decrypted internal data for advanced analysis. Choose a path separate from your save.
* Import decrypted data… — Replace the session data with a compatible raw dump. Save pending edits first. For a regular save, use Open save….
* Exit — Close the application. Save any changes you want to keep first.
* Item lookup… — Look up names and IDs. To add an item, use Bag.
* Language → Español / English — Switch languages without closing the save or translating nicknames. The preference is stored in %LOCALAPPDATA%\\DQMJoker3Pro\\language.txt. Some descriptions and notes may remain in Spanish.
* General — Edit the player name, carried gold and bank balance. The version field is read-only.

## Monsters

Select a monster in the active party, substitutes or reserve. If two share a nickname, check the serial number. You can edit nickname, level, experience, current and maximum HP and MP, attack, defence, agility, wisdom and free points. Check level and experience together after editing.

* 
* Add monster — Open the creator and transfer tools.
* … beside the species — Open the species picker. Recheck size, fixed trait and caps after changing species.
* View details — Open the species entry in the encyclopedia.
* Pedigree… — Edit both family branches, parent nicknames and the four grandparent species. Changing a species leaves its nickname unchanged.
* Family tree… — View the monster and two generations of ancestors without editing the record.
* Compare and simulate… — Choose two monsters to compare stats and estimate level 1 offspring. The simulation leaves both parents intact and creates no offspring.
* Find synthesis… — Find a target by name, family or ID. Inspect possible routes and available monsters in the party and reserve. Alternative routes may rely on the same monster.
* Limits and synthesis… — Compare all six stored stats with the species reference and current, +100 and ★★ estimates. Also shows EXP thresholds. Reading the limits.
* Synthesis — Change the counter from +0 to +100. The editor labels +100 as X. This does not generate ancestors or run a full synthesis.
* ★★ synthesis… — At +100, enable double star for this monster. It allows level 120, an extra tree and a 20% larger trait budget. Resolve warnings before removing it. Story progress, EXP and stats stay unchanged.
* Check code… — Check the internal code and level 120 EXP threshold. Review the proposal before choosing Apply. See Monster review for batch changes.
* Seeds… — Preview a super seed and possible losses to other stats. No items are consumed. The budget is 600 points. HP and attack cost 2 per point, other stats cost 1. The subtotal excludes equipment and skills.
* Clone to reserve — Copy the monster to the first free slot with a new serial. It can inherit issues from the original. Check for shared equipment too.
* Export monster… — Write one monster and its serial to the editor’s .j3mon format. This excludes the accessory inventory and the rest of the save.
* Import monster… — Read a .j3mon, check its format and confirm to add it to the reserve. An occupied serial blocks the transfer. Take extra care with legacy files lacking a serial.
* History… — Review changes logged during the session. Earlier entries retain their original language.
* Export history as TXT — Write the log to a text file. Review names and other personal data before sharing it.

## Size, traits and skills

Green means within the estimated cap, red means above it and grey means an estimate or input is missing. Hover over the indicator. Growth caps exclude external bonuses and may differ from the stats you see in battle.

* Size button — Click the size below Synthesis or the first Traits picker. Preview the changes. The editor preserves the proportion of each cap when both sizes have estimates. Otherwise it keeps the stored values.
* Replace custom traits with natural traits for this size — Enable this to load the available reference traits. Clear it to keep custom traits. Trees and points are retained. Check for overflow.
* Traits → … — The first slot is reserved for size. Other pickers offer non-size traits. Check the fixed trait, slot count and total cost.
* Restore natural traits… — Preview the species reference traits for the current size and stage. Applying replaces custom traits.
* Skills → … — Pick a tree and adjust its points. Check free points and avoid duplicate trees or trees outside available slots.

Each party group has four spaces. Small and normal bodies use one, Mega two, Giga three and Ultra four. Rearrange the group in game if needed. The editor does not move party members automatically.

7.5.2. For normal-sized ★★ monsters with both permanent reflection traits and no extra actions, the observed base HP caps are 181 for Platinum King Slime with Hard Metal Body and 289 for Itaburu with Super Hard Metal Body. These values apply to those builds only.

## Creation and transfers

In Monsters → + Add monster, search for a species and select it before customizing. Selecting another reloads its defaults. Check the nickname, size, starting tree and pedigree in the preview.

* Fill in — Fill both branches again from the selected recipe. The manual option without a pedigree clears the fields. Use this before editing ancestors by hand.
* Suggest grandparents — Look for a two-parent recipe to populate the selected branch, when available.
* Create with ★★ and +100 (experimental, leaves story progress unchanged) — Prepare the new monster at the advanced stage. Story progression stays unchanged.
* Create (experimental) — Confirm the draft and add the level 1 monster to the reserve. Starting stats are estimates. Test the copy in game before using it as a parent.
* Transfer from another save with original serial number… — Open another SaveData as the source. Candidates must have a unique serial available in the destination. A collision can keep a monster off the list.
* Add to reserve — Confirm the selected transfer with its original serial. The source accessory inventory stays in that save. Check the imported monster’s equipment links.

If the creation button is disabled, read the preview message. Check the nickname and starting tree, and make sure each ancestor pair is either complete or empty.

## Accessories and seals

Select a piece by serial number. Several pieces may have the same name. Check who wears it before editing a shared accessory.

* Edit accessory… — Change an existing piece’s type and assign seals to unlocked slots. Its serial and slot count stay the same. Applying updates codes, links and equipped copies with that serial.
* Change free seal… — Select an unassigned seal and its new bonus. This retains the serial and recalculates the code. To free one, first clear its accessory slot and apply.
* Check accessories and seals… — Open a report with errors, warnings, accessories, seals and equipped copies. You can copy its text. Viewing the report leaves the save unchanged.
* Apply in the report — Available only when the 7.5 code error pattern is detected. Recalculate affected codes without changing stats or reassigning seals. Check the report again and save a copy.

Errors covers incorrect codes, duplicate IDs and slot or link problems. Warnings can indicate shared items or a difference between the equipped copy and the bag record. Review all wearers before editing a shared piece.

## Encyclopedia, bag and guide

In Encyclopedia, search by name, family, trait, tree, combination or ID and filter by registration status. Choose a row to read its entry. Use Ctrl or Shift to select several.

* Register selection — Register the selected species in the collection without adding monsters to the reserve.
* Unregister selection — Clear collection flags. Species you still own are protected.
* Edit encounters… — Set or clear encounter flags. This is experimental. For some story enemies the flag may indicate a victory. Test on a copy.
* Guide — Filter by group and search for names, elements or effects. To find which trees teach an ability, select Skill trees and enter its name. Check the required points in the result.

Editing a single item. In Bag → All, clear In bag only, search for an item, select its row, enter a quantity and choose Apply or press Enter. A quantity of zero removes it.

* All — Filter and edit individual entries. Batch controls are available under Consumables, Skill books, Materials and Key items.
* In bag only — Show items with a positive quantity.
* Changes only — Show quantities that differ from the opening values.
* Apply — Set the selected row to the entered quantity if editable and within its cap. Accessories and seals have a separate tab.
* Restore initial amount — Restore the selected row’s quantity from when the save was opened.
* Add 1 to all — Increment each editable item in this category up to its cap, including items currently at zero.
* Set all to 99 — Set each quantity to 99 or its individual cap, whichever is lower. This can reduce quantities above 99.
* Set all to 900 — Set each quantity to 900 or its individual cap, whichever is lower.
* Undo last batch — Undo the last batch for that category during this session. Entries later changed to a different value are kept.

Batches affect the entire category, even rows hidden by filters. Changing Key items can block story progression. Keep an earlier save.

## Monster review

Double-click a row to jump to the monster. For supported records with a matching starting code, the editor recalculates the internal code when covered fields change. A matching code can coexist with a stat above the game’s limit.

* Only show pending rebuilds — Show records with a pending code or EXP issue detected by the rebuild tool.
* ★★ only — Show monsters with the double-star flag.
* Lv. 120 with EXP issues — Find level 120 records with potential experience or threshold inconsistencies.
* Compare with backup… — Choose an earlier save as a comparison baseline. The active save stays open.
* Use original file — Return to the state at opening as the comparison baseline. This does not undo edits.
* Restore from backup… — Look for the selected monster in an earlier backup of the same save. Check the preview and apply to restore its record.
* Diagnose and repair… — Show findings for the selected record. When applicable, refund excess points or try a synthesis value with natural traits. The dialog may offer inspection only.
* Refund excess points — When available, trim excess tree points and return them to the same monster. Refunds that would take free points above 999 are blocked.
* Rebuild selected… — Preview the proposed rebuild for one monster. It may recalculate its code and adjust minimum EXP or the level 120 threshold. Check warnings before applying.
* Rebuild filtered list… — Prepare a rebuild for candidates in the visible list. Check the change count and skipped entries. Apply only if the scope matches your intent.

If the game rejects a monster, compare against a backup, inspect all six stat caps and check equipment. If the problem persists, restore the previous record before using it as a parent. Local checks cannot certify online eligibility.

