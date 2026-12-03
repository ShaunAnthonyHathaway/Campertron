## Search examples

Search files to read or copy into your [settings folder](../../docs/getting-started.md#the-settings-folder). None of them is enabled, so copying one starts nothing: check **Enabled (autoRun)** in an interface, or write `autoRun: true`, when the Monitoring should check it. [Searches and consecutive stays](../../docs/searches.md) explains every part, and the [settings reference](../0.1/README.md) lists every setting.

| File | What it shows |
|---|---|
| [MovingStay.yaml](MovingStay.yaml) | A consecutive stay of at least 3 nights where **different campsites may cover different nights**: "May require changing campsites between nights." This is what a search does when `stayAtOneCampsite` is `false` or missing. |
| [StayAtOneCampsite.yaml](StayAtOneCampsite.yaml) | The same search with **Stay at one campsite without moving** (`stayAtOneCampsite: true`): only stays where one campsite is open every night. |
| [BlankSearch.yaml](BlankSearch.yaml) | The blank search that **New search** writes, with two comment lines added. It has no campground, so it is skipped until you choose one. |

The two stay examples name Watchman Campground in Zion National Park (ID 232445), like the [example search](../0.1/ZionConfig.yaml); change `campgroundID`, the dates and the people to yours. Saving a search in an interface keeps the comments at the top of these files.
