# How to Create a New Town Pack (Zero Code Changes)

Every town or city in **HomeTown Story** is a self-contained **Town Pack** (`ScriptableObject` + optional Unity Addressables / Play Asset Delivery pack). You never edit game scripts to add a new town.

## Steps

1. In Unity, open the top menu: **`Tools > HomeTown Story > Town Pack Creator`**.
2. Enter:
   - **Town ID** (lowercase, no spaces, e.g., `banswara` or `udaipur`)
   - **Display Name** (e.g., `Banswara`)
   - **Region** (e.g., `Rajasthan`)
   - **Origin Latitude / Longitude** (from OpenStreetMap)
   - Uncheck **Bundled in Base APK** if this town should download separately via **Play Asset Delivery**
3. Optionally select an **OpenStreetMap Overpass JSON** file for roads/buildings.
4. Click **Create Blank / OSM-Imported Town Pack**.
5. Select the generated asset inside `Assets/Data/TownPacks/TownPack_<id>.asset` and customize in the Inspector:
   - **Roads** (`pointsXZ`, `width`, `isMainRoad`)
   - **Buildings** (`displayName`, `category`, `centerXZ`, `sizeXZ`, `height`, `isEnterable`, `isProtected` for places of worship)
   - **Water Bodies**, **Trees**, and **Vehicle Spawns**
   - **Travel Links** (Road / Train / Plane ticket cost & target town ID)
6. The tool automatically registers your town inside `Assets/Data/TownPackRegistry.asset`.
7. **For separate Android download (Play Asset Delivery):**
   - Open `Window > Asset Management > Addressables > Groups`.
   - Create a new group (e.g., `Town_<id>`).
   - Drag `TownPack_<id>.asset` into that group and set its Addressable key to `town_pack_<id>` (matching `addressablePackKey`).
   - Install `com.unity.addressables.android` and `com.google.play.assetdelivery` to pack that group as an On-Demand or Fast-Follow Android Asset Pack.
8. Travel to the new town in-game — player money, inventory, character customization, owned vehicles, and progress carry over automatically via `SaveManager`.

## Attribution
Always keep `"Map data © OpenStreetMap contributors"` in the town pack's **OSM Attribution** field when using OpenStreetMap roads or building footprints.
