# Liber Terra

![Liber Terra mod icon](mod/modicon.png)

Don't you wish you could actually _read_ more books in Vintage Story? Find them in ruins, pull them out of bony soil, and feel like the world has a library larger the current lore?

Yeah. Same.

So: the lore is a little ambiguous about _where_ and _when_ we are. Liber Terra fills that uncertain past with surviving literature from antiquity through the late medieval period — the stuff we still have usable public-domain text for.

Epics. Chronicles. Romances. Sagas. From ancient Greece and India through medieval Europe and the Islamic golden age, if a clean public-domain English edition exists, it's fair game.

There are few formatting issues I noticed in some book such as the lines being longer than book allow in vintage story. But for alpha is good enough.

Note this will make it hard to get actual lore from the game, since we are dilluating loot tables with plenty of books.

However now you can try to collect all volumes of Beoweulf!

## What you get

- **92 historical works, 637 readable volumes** — see [the library](#the-library) below
- Creative inventory under the Liber Terra tab — real lore books with aged/rotten covers
- One **Liber Terra: Random Library Book** stackrandomizer that rolls any volume and cover color
- Rare world loot from bony soil panning, vanilla ruin chests, and Better Ruins chests
- Lore books are **throwable** like stones (hold use); tap use still opens them to read
- **Book piles** on the floor — sneak + place any book into stacks of up to 17, in eight layouts
- Plays along with [Bookbinders](https://mods.vintagestory.at/bookbinders), [Book Trader](https://mods.vintagestory.at/show/mod/13893), and [Some Disassembly Required](https://mods.vintagestory.at/somedisassemblyrequired) when they are installed — see [compatibility](#compatibility)

Supports **Vintage Story 1.22.2–1.22.8** and **1.23.0-pre.5**. On the preview, the optional [FPS monitor](tools/LiberTerraPerf/README.md) compares book rendering on and off in the same scene.

## What is new

> ### Catalog — eight astronomy works, 74 volumes
>
> The library now has a sky-lore shelf: Pliny's Natural History (vol. 1),
> Seneca's Natural Questions, Plato's Timaeus, Ptolemy's Tetrabiblos (with
> Almagest extracts), Aratus's Phaenomena, Aristotle's On the Heavens,
> Peters & Knobel's edition of Ptolemy's star catalogue, and the Surya
> Siddhanta. French Almagest and Book of Fixed Stars editions wait until
> non-English volumes have a language story.

> ### v0.6.0 — READ A BOOK
>
> Every modeled book in the **Resonance Archives** is now a real book you can
> take and read. That includes the floor piles, stacks, and rows, plus the
> books in intact, ruined, and lore bookshelves. Right-click to take one, or
> Ctrl + right-click to take several.
>
> As a shelf empties, its remaining books keep the exact leaning, stacked, and
> shelved poses the ruin designers gave them. The displays are filled with
> distinct readable volumes — mostly Liber Terra books, with occasional
> vanilla lore — and a lore shelf still gives its specially marked discovery
> book first.
>
> **Not yet:** vanilla's separate large-book props — open, closed, standing,
> piled, lectern, and very-large bookstand variants — were not converted in
> v0.6.0. They remain decorative, so their books still cannot be taken.

> ### v0.5.0 — Nine works, 53 new volumes
>
> The previous catalog expansion added classics from Classical Greece and
> Rome, medieval Arabic and Italian literature, Old English, Ancient Sanskrit,
> and Ancient Irish tradition. It was suggested by @Kynorr.

## The library

**92 works, 637 readable volumes.** Long texts are split so a single book stays
readable in the GUI — Heimskringla alone is 25 volumes, so "collect the whole set"
is a real project.

| Tradition | Works | Volumes | Highlights |
| ------------------- | ----: | ------: | ---------- |
| Old English | 11 | 86 | Beowulf, the Anglo-Saxon Chronicle, Bede, Ælfric's homilies |
| Early Middle English | 4 | 31 | Layamon's Brut, Havelok the Dane, King Horn |
| Old French | 8 | 45 | The Song of Roland, Chrétien de Troyes, Marie de France, Wace |
| Middle High German | 3 | 31 | The Nibelungenlied, Wolfram's Parzival |
| Old Norse | 12 | 77 | Heimskringla, Burnt Njal, Grettir, both Eddas |
| Welsh | 2 | 11 | The Mabinogion, Historia Brittonum |
| Ancient Irish | 1 | 11 | Táin Bó Cúalnge |
| Iberian | 1 | 10 | Chronicle of the Cid |
| Medieval Latin | 22 | 119 | Boethius, Gerald of Wales, Villehardouin, Malmesbury, monastic rules |
| Medieval Arabic | 1 | 2 | The Awakening of the Soul |
| Medieval Italian | 2 | 12 | The Divine Comedy, La Vita Nuova |
| Classical Latin | 11 | 91 | Virgil, Lucretius, Pliny, Seneca, Caesar, Cicero |
| Classical Greek | 12 | 89 | Homer, Plato, Ptolemy, Aratus, Aristotle, Aesop, Sophocles |
| Ancient Sanskrit | 2 | 22 | Sakoontala, the Surya Siddhanta |
| **Total** | **92** | **637** | |

The latest nine-work expansion was suggested by @Kynorr.

In game, `/liberterra list` prints the same catalog, and every volume sits in the
creative **Liber Terra** tab.

<details>
<summary><strong>Full catalog</strong> — every work, its volume count, and its source</summary>

#### Old English

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Alfred's Soliloquies of Augustine | 2 | `alfredsoliloquies` | [PG 40341](https://www.gutenberg.org/ebooks/40341) |
| Bede's Ecclesiastical History | 15 | `bedeecclesiastical` | [PG 38326](https://www.gutenberg.org/ebooks/38326) |
| Beowulf | 3 | `beowulf` | [PG 981](https://www.gutenberg.org/ebooks/981) |
| Codex Junius 11 | 4 | `codexjunius` | [PG 618](https://www.gutenberg.org/ebooks/618) |
| Elene, Judith, and Other Poems | 3 | `elenejudith` | [PG 15879](https://www.gutenberg.org/ebooks/15879) |
| Game and Playe of the Chesse | 6 | `chessgame` | [PG 10672](https://www.gutenberg.org/ebooks/10672) |
| Homilies of the Anglo-Saxon Church | 19 | `aelfrichomilies` | [PG 38334](https://www.gutenberg.org/ebooks/38334) |
| Old English Chronicles | 20 | `oechronicles` | [PG 37848](https://www.gutenberg.org/ebooks/37848) |
| Old English Poems | 4 | `oldenglishpoems` | [PG 31172](https://www.gutenberg.org/ebooks/31172) |
| On the Ruin of Britain | 1 | `gildas` | [PG 1949](https://www.gutenberg.org/ebooks/1949) |
| The Anglo-Saxon Chronicle | 9 | `anglosaxonchronicle` | [PG 657](https://www.gutenberg.org/ebooks/657) |

#### Early Middle English

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| King Horn | 10 | `kinghorn` | [PG 42713](https://www.gutenberg.org/ebooks/42713) |
| Layamon's Brut | 6 | `layamonbrut` | [PG 14305](https://www.gutenberg.org/ebooks/14305) |
| Selections from Early Middle English | 7 | `earlymiddleenglish` | [PG 26413](https://www.gutenberg.org/ebooks/26413) |
| The Lay of Havelok the Dane | 8 | `havelok` | [PG 32049](https://www.gutenberg.org/ebooks/32049) |

#### Old French

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Aucassin and Nicolete | 2 | `aucassin` | [PG 1578](https://www.gutenberg.org/ebooks/1578) |
| Cliges | 4 | `cliges` | [PG 2414](https://www.gutenberg.org/ebooks/2414) |
| Four Arthurian Romances | 15 | `chretienromances` | [PG 831](https://www.gutenberg.org/ebooks/831) |
| Lays of Marie de France | 6 | `mariedefrance` | [PG 11417](https://www.gutenberg.org/ebooks/11417) |
| Old French Romances | 3 | `oldfrenchromances` | [PG 5988](https://www.gutenberg.org/ebooks/5988) |
| The Song of Roland | 3 | `songofroland` | [PG 391](https://www.gutenberg.org/ebooks/391) |
| Wace: Roman de Brut | 5 | `wacebrut` | [PG 10472](https://www.gutenberg.org/ebooks/10472) |
| Wace: Roman de Rou | 7 | `romanderou` | [PG 41163](https://www.gutenberg.org/ebooks/41163) |

#### Middle High German

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Parzival, Volume 1 | 13 | `parzival1` | [PG 47297](https://www.gutenberg.org/ebooks/47297) |
| Parzival, Volume 2 | 9 | `parzival2` | [PG 47298](https://www.gutenberg.org/ebooks/47298) |
| The Nibelungenlied | 9 | `nibelungenlied` | [PG 1151](https://www.gutenberg.org/ebooks/1151) |

#### Old Norse

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Eirik the Red's Saga | 1 | `eirik` | [PG 17946](https://www.gutenberg.org/ebooks/17946) |
| Gunnlaug the Worm-Tongue | 1 | `gunnlaug` | [PG 24421](https://www.gutenberg.org/ebooks/24421) |
| Haco's Expedition Against Scotland | 2 | `haco` | [PG 18299](https://www.gutenberg.org/ebooks/18299) |
| Heimskringla | 25 | `heimskringla` | [PG 598](https://www.gutenberg.org/ebooks/598) |
| Laxdaela Saga | 6 | `laxdaela` | [PG 17803](https://www.gutenberg.org/ebooks/17803) |
| Sagas of Olaf Tryggvason and Harald | 6 | `olafharald` | [PG 22093](https://www.gutenberg.org/ebooks/22093) |
| The Elder Edda | 8 | `elderedda` | [PG 14726](https://www.gutenberg.org/ebooks/14726) |
| The Prose Edda | 6 | `proseedda` | [PG 18947](https://www.gutenberg.org/ebooks/18947) |
| The Saga of Grettir the Strong | 6 | `grettir` | [PG 347](https://www.gutenberg.org/ebooks/347) |
| The Story of Burnt Njal | 10 | `burntnjal` | [PG 597](https://www.gutenberg.org/ebooks/597) |
| The Story of Frithiof the Bold | 1 | `frithiof` | [PG 24420](https://www.gutenberg.org/ebooks/24420) |
| The Volsunga Saga | 5 | `volsunga` | [PG 1152](https://www.gutenberg.org/ebooks/1152) |

#### Welsh

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Historia Brittonum | 2 | `nennius` | [PG 1972](https://www.gutenberg.org/ebooks/1972) |
| The Mabinogion | 9 | `mabinogion` | [PG 5160](https://www.gutenberg.org/ebooks/5160) |

#### Ancient Irish

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Táin Bó Cúalnge | 11 | `irishepic` | [PG 16464](https://www.gutenberg.org/ebooks/16464) |

#### Iberian

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Chronicle of the Cid | 10 | `cid` | [PG 8491](https://www.gutenberg.org/ebooks/8491) |

#### Medieval Latin

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Barlaam and Ioasaph | 7 | `barlaam` | [PG 749](https://www.gutenberg.org/ebooks/749) |
| Bernard's Life of St. Malachy | 8 | `bernardmalachy` | [PG 25761](https://www.gutenberg.org/ebooks/25761) |
| Chronicle of Jocelin of Brakelond | 7 | `jocelin` | [PG 37780](https://www.gutenberg.org/ebooks/37780) |
| Early Lives of Charlemagne | 4 | `charlemagne` | [PG 48870](https://www.gutenberg.org/ebooks/48870) |
| Glanville on the Laws of England | 8 | `glanville` | [PG 71142](https://www.gutenberg.org/ebooks/71142) |
| Historia Calamitatum | 3 | `calamitatum` | [PG 14268](https://www.gutenberg.org/ebooks/14268) |
| History of the Franks | 10 | `franks` | [PG 74955](https://www.gutenberg.org/ebooks/74955) |
| Itinerary Through Wales | 5 | `walesitin` | [PG 1148](https://www.gutenberg.org/ebooks/1148) |
| Itinerary of Benjamin of Tudela | 4 | `benjamin` | [PG 14981](https://www.gutenberg.org/ebooks/14981) |
| Letters of Abelard and Heloise | 4 | `abelardletters` | [PG 35977](https://www.gutenberg.org/ebooks/35977) |
| Mediaeval Lore from Bartholomew Anglicus | 4 | `bartholomew` | [PG 6493](https://www.gutenberg.org/ebooks/6493) |
| Origin and Deeds of the Goths | 3 | `jordanes` | [PG 14809](https://www.gutenberg.org/ebooks/14809) |
| Petrus Peregrinus on the Magnet | 1 | `peregrinus` | [PG 50524](https://www.gutenberg.org/ebooks/50524) |
| St. Benedict's Rule for Monasteries | 2 | `benedict` | [PG 50040](https://www.gutenberg.org/ebooks/50040) |
| Tales from the Gesta Romanorum | 5 | `gestaromanorum` | [PG 58655](https://www.gutenberg.org/ebooks/58655) |
| The Consolation of Philosophy | 4 | `boethius` | [PG 14328](https://www.gutenberg.org/ebooks/14328) |
| The Deeds of God Through the Franks | 8 | `deedsfranks` | [PG 4370](https://www.gutenberg.org/ebooks/4370) |
| The Description of Wales | 2 | `walesdesc` | [PG 1092](https://www.gutenberg.org/ebooks/1092) |
| The Lady Poverty | 2 | `ladypoverty` | [PG 66025](https://www.gutenberg.org/ebooks/66025) |
| The Plays of Roswitha | 3 | `roswitha` | [PG 59770](https://www.gutenberg.org/ebooks/59770) |
| Villehardouin: Chronicle of the Fourth Crusade | 5 | `villehardouin` | [PG 6032](https://www.gutenberg.org/ebooks/6032) |
| William of Malmesbury's Chronicle | 20 | `malmesbury` | [PG 50778](https://www.gutenberg.org/ebooks/50778) |

#### Medieval Arabic

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| The Awakening of the Soul | 2 | `soulawakening` | [PG 34572](https://www.gutenberg.org/ebooks/34572) |

#### Medieval Italian

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| La Vita Nuova | 2 | `lavitanuova` | [PG 41085](https://www.gutenberg.org/ebooks/41085) |
| The Divine Comedy | 10 | `divinecomedy` | [PG 1004](https://www.gutenberg.org/ebooks/1004) |

#### Classical Latin

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Caesar: Gallic War | 14 | `caesar` | [PG 10657](https://www.gutenberg.org/ebooks/10657) |
| Cicero: De Officiis | 11 | `ciceroofficiis` | [PG 47001](https://www.gutenberg.org/ebooks/47001) |
| Cicero: On Friendship and Old Age | 3 | `cicerofriendship` | [PG 2808](https://www.gutenberg.org/ebooks/2808) |
| Horace: Odes | 3 | `horaceodes` | [PG 5432](https://www.gutenberg.org/ebooks/5432) |
| On the Nature of Things | 7 | `lucretius` | [PG 785](https://www.gutenberg.org/ebooks/785) |
| Pliny: Natural History | 20 | `pliny` | [PG 57493](https://www.gutenberg.org/ebooks/57493) |
| Roman Farm Management: The Treatises of Cato and Varro | 8 | `romanfarm` | [PG 12140](https://www.gutenberg.org/ebooks/12140) |
| Seneca: Natural Questions | 11 | `senecaquestions` | [PG 76392](https://www.gutenberg.org/ebooks/76392) |
| The Aeneid | 11 | `aeneid` | [PG 228](https://www.gutenberg.org/ebooks/228) |
| The Bucolics and Eclogues | 1 | `bucolics` | [PG 230](https://www.gutenberg.org/ebooks/230) |
| The Georgics | 2 | `georgics` | [PG 232](https://www.gutenberg.org/ebooks/232) |

#### Classical Greek

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Aesop's Fables | 4 | `aesop` | [PG 21](https://www.gutenberg.org/ebooks/21) |
| Aratus: Phaenomena | 1 | `aratus` | [Theoi](https://www.theoi.com/Text/AratusPhaenomena.html) |
| Aristotle: On the Heavens | 4 | `ontheheavens` | [MIT Classics](https://classics.mit.edu/Aristotle/heavens.html) |
| Marcus Aurelius: Meditations | 6 | `meditations` | [PG 2680](https://www.gutenberg.org/ebooks/2680) |
| Oedipus the King, Oedipus at Colonus, and Antigone | 4 | `sophocles` | [PG 31](https://www.gutenberg.org/ebooks/31) |
| Plato: The Republic | 18 | `republic` | [PG 1497](https://www.gutenberg.org/ebooks/1497) |
| Plato: Timaeus | 6 | `timaeus` | [PG 1572](https://www.gutenberg.org/ebooks/1572) |
| Ptolemy: Tetrabiblos | 8 | `tetrabiblos` | [PG 70850](https://www.gutenberg.org/ebooks/70850) |
| Ptolemy's Catalogue of Stars | 7 | `almageststars` | [Archive.org](https://archive.org/details/ptolemyscataloqu00ptoluoft) |
| The Argonautica | 5 | `argonautica` | [PG 830](https://www.gutenberg.org/ebooks/830) |
| The Iliad | 16 | `iliad` | [PG 6130](https://www.gutenberg.org/ebooks/6130) |
| The Odyssey | 10 | `odyssey` | [PG 1727](https://www.gutenberg.org/ebooks/1727) |

#### Ancient Sanskrit

| Work | Vols | `give` code | Source |
| ---- | ---: | ----------- | ------ |
| Sakoontala | 5 | `sakoontala` | [PG 12169](https://www.gutenberg.org/ebooks/12169) |
| The Surya Siddhanta | 17 | `suryasiddhanta` | [Archive.org](https://archive.org/details/surya-siddhanta-burgess-translation_202109) |

</details>

## Where books turn up

| Source | Coverage | What happens |
| ------ | -------- | ------------ |
| **Vanilla book clutter** | Every supported prop | Floor `bookpile`, `bookstack`, and `bookrow` scenery converts into persistent piles of actual readable books when its chunk loads, including in existing worlds |
| **Book-bearing clutter shelves** | Every modeled standard-size book | Intact, ruined, mixed-content, and lore shelves keep their frames while their decorative books become removable readable books in their exact authored poses |
| **Bony soil panning** | ~1% per pan | A library book is added to the pan drop table for every `bonysoil` variant |
| **Vanilla ruin lore** | ~1 in 3 of those rolls | Weight 0.5 next to vanilla's 1.0 in the `villager`, `tobias`, `research`, `diaries`, and `jonas` lore pools |
| **Better Ruins ruin lore** | ~3% of those rolls | Weight 8 in that mod's `newlore` pool, whose own entries total 251 — only applies if Better Ruins is installed |

Every random-loot source rolls the same **Liber Terra: Random Library Book**
randomizer, so any volume can show up in any aged or rotten cover. Converted
clutter and shelves are filled with distinct readable books instead of yielding
the decorative props they replaced.

The **Vanilla ruin lore** row is the dilution warning in numbers: about a third
of the lore you would have found in vanilla ruins is now a medieval book instead.

## Throwing books

Tap use to read a lore book. Hold use for about a second, then release, to throw it. Thrown books always drop on impact so volumes are not destroyed.

## Book piles

Sneak + right-click any book onto the ground to start a floor pile. Add more the same way; right-click empty-handed to take from the top. Ctrl adds or takes several at once. Capacity is 17 mixed volumes per block, and covers render from the real books rather than a custom model.

Vanilla ruin `bookpile`, `bookstack`, and `bookrow` clutter now becomes the same kind of real pile when its chunk loads, including structures already present in a saved world. Each prop keeps its authored book count and pile/stack/row character, but its decorative shapes are replaced by distinct readable volumes: mostly Liber Terra books, with roughly one vanilla research/Jonas lore book in four.

Ruined clutter bookshelves are covered separately because their books are baked into the shelf model. The wooden frame stays in place, while its 1–14 modeled books become a persistent inventory of visibly different readable books. Right-click takes one, or Ctrl + right-click takes several; double-sided shelves keep separate books on each face. Vanilla lore shelves still yield their specially marked discovery book first.

A held stack of books piles too: each sneak + right-click lays its top book down and re-wraps whatever is still in your hands.

Press **F** while looking at a pile to choose **Messy**, **Neat**, **Tumbled**, **Shelved**, **Leaning**, **Uneven**, **Bridged**, or **Scattered**. With a book in hand the key opens the layout picker; with both hands empty it steps to the next layout.

Worlds that already had loose lore books on the floor in vanilla Quadrants ground storage keep those piles; take and break them as usual. Decorative ruin book clutter and every clutter-shelf design containing modeled books are migrated; newly placed loose books go into Liber Terra piles instead.

## Compatibility

Nothing here is a dependency. Each patch under `mod/assets/liberterra/compatibility/<modid>/`
carries a `dependsOn` for that mod, so it is skipped outright when the mod is absent.

| Mod | What Liber Terra does about it |
| --- | --- |
| [Better Ruins](https://mods.vintagestory.at/betterruins) | Library books in its ruin chests — see the table above |
| [Bookbinders](https://mods.vintagestory.at/bookbinders) | `bookbinders:book-normal-*` gets `BookPileable`, `BookStackable` and `BookThrowable`, so its books pile, carry and throw like vanilla's. The collection joins its **Library** creative tab, and found lore books get the same `combustibleProps` it gives written ones. |
| [Book Trader](https://mods.vintagestory.at/show/mod/13893) | Twelve library books added to the trader's selling list: six single-volume works, six first volumes. Nothing is added to its buying list — that mod deliberately buys only player-written books. |
| [Some Disassembly Required](https://mods.vintagestory.at/somedisassemblyrequired) | Its shears recipe for books works on a book pile: sneak and hold right-click with shears to cut the top book into leather and parchment. No patch involved — the pile runs the recipe in vanilla's `GroundStoredProcessable` behavior on its top book, so any mod using that behavior on books works too. |

**Book Trader targets 1.19.x** and is reported not to load on 1.22. Its patch ships inert
until the mod catches up.

Book mods build on vanilla's two `book-*` / `lore-book-*` families, and `BookCodes` matches
on the code path without checking the domain — so a book from any mod that follows the same
naming piles and stacks without being named here. Covers come off the book's own item rather
than the game domain, which is what lets Bookbinders' white and dark blue render on a carried
stack.

## Roadmap

Other ideas and contributors welcome.

## Install

1. Grab the latest `LiberTerra-*.zip` from [Releases](https://github.com/lalmei/liber-terra/releases), or build from source below.
2. Drop the zip in your Vintage Story `Mods` folder, or extract it to `Mods/LiberTerra`.
3. Launch the game and enable **Liber Terra** in the mod manager.

## Commands

| Command                          | Description                                                  |
| -------------------------------- | ------------------------------------------------------------ |
| `/liberterra list`               | List volumes                                                 |
| `/liberterra give <code>`        | Give a complete volume (e.g. `beowulf`, `songofroland-vol1`) |
| `/liberterra giveall <baseCode>` | Give every volume of a work (e.g. `songofroland`)            |

## Build

```bash
make download   # cache catalog texts (network)
make assets     # download missing texts and regenerate lore + lang assets
make build      # compile from committed assets (offline)
make package    # build and zip from committed assets (offline)
make install    # install the zip into ~/Library/Application Support/VintagestoryData/Mods
make deploy     # bump the patch version, then install the zip
make moddb-preview  # render and open the ModDB description locally
make moddb-copy     # copy paste-ready TinyMCE HTML to the clipboard
```

Normal builds, packages, installs, and CI runs never fetch source texts. The generated
lore assets are committed to the repository; only `download`, `assets`, and `refresh` perform
catalog-maintenance work that can use the network.

`deploy` always moves the patch number, so a build sitting in the Mods folder never claims a
version that is already tagged or published. Use `install` to reinstall the version you have.
Both `mod/modinfo.json` and `LiberTerraModMetadata.Version` are rewritten together — see
`make bump-version VERSION=x.y.z` for setting an exact one.

Needs [uv](https://docs.astral.sh/uv/), a .NET 10 SDK, and Vintage Story at `/Applications/Vintage Story.app` (or set `VINTAGE_STORY`). Python tooling and docs deps are managed from the root `pyproject.toml` / `uv.lock` — `make` targets run them via `uv run`.

CI builds the release ZIP against 1.22.2 and also runs the game tests against 1.23.0-pre.5. To test a separate macOS preview without changing your main installation, point `VINTAGE_STORY` at the app bundle. The build finds the assemblies in `Contents/MacOS` and the tests read the game assets in `Contents/Resources`.

```sh
VINTAGE_STORY="$HOME/Applications/Vintage Story 1.23.0-pre.5.app" make test-game
```

## License

Mod code is yours to use with the project. The book text is public-domain material redistributed from Project Gutenberg, the Internet Archive, MIT's Internet Classics Archive, and Theoi Classical Texts — please don't imply any of them endorsed your medieval book hoarding. Project Gutenberg does not endorse Liber Terra.
