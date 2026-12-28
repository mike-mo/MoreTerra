#Requires -Version 7.4
<#
Refresh the compatibility tables in Items.xml from a local Windows copy of Terraria.
Only numeric IDs and their names are used. The game is not launched. No sprites,
descriptions, localization files or game palettes are written to the project.
#>
param([Parameter(Mandatory)][string]$TerrariaExe)
$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot '..\WorldView\Resources\Items.xml'
$text = [IO.File]::ReadAllText($path)

function Get-Ids($metadata, $type) {
    $ids = @{}
    foreach ($handle in $type.GetFields()) {
        $field = $metadata.GetFieldDefinition($handle)
        if ($field.GetDefaultValue().IsNil -or !($field.Attributes -band [Reflection.FieldAttributes]::Public)) { continue }
        $constant = $metadata.GetConstant($field.GetDefaultValue())
        $id = [int]$metadata.GetBlobReader($constant.Value).ReadConstant($constant.TypeCode)
        if ($id -gt 0) { $ids.Add($id, $metadata.GetString($field.Name)) }
    }
    return $ids
}

function Get-ItemNames($pe, $metadata) {
    foreach ($handle in $metadata.ManifestResources) {
        $entry = $metadata.GetManifestResource($handle)
        if ($metadata.GetString($entry.Name) -ne 'Terraria.Localization.Content.en-US.Items.json') { continue }
        $section = $pe.GetSectionData([int]$pe.PEHeaders.CorHeader.ResourcesDirectory.RelativeVirtualAddress)
        $offset = [int]$entry.Offset
        $length = [BitConverter]::ToInt32([byte[]]$section.GetContent($offset, 4), 0)
        $json = [Text.Encoding]::UTF8.GetString([byte[]]$section.GetContent($offset + 4, $length))
        return ($json.TrimStart([char]0xfeff) | ConvertFrom-Json -AsHashtable).ItemName
    }
    throw 'No English item name lookup found.'
}

$stream = [IO.File]::OpenRead((Resolve-Path -LiteralPath $TerrariaExe))
try {
    $pe = [Reflection.PortableExecutable.PEReader]::new($stream)
    $metadata = [Reflection.Metadata.PEReaderExtensions]::GetMetadataReader($pe)
    $ids = @{}
    foreach ($handle in $metadata.TypeDefinitions) {
        $type = $metadata.GetTypeDefinition($handle)
        $name = $metadata.GetString($type.Name)
        if ($metadata.GetString($type.Namespace) -eq 'Terraria.ID' -and $name -in 'TileID','WallID','ItemID') {
            $ids[$name] = Get-Ids $metadata $type
        }
    }
    $names = Get-ItemNames $pe $metadata
} finally {
    if ($pe) { $pe.Dispose() }
    $stream.Dispose()
}

# MoreTerra's terrain swatches. Objects of the same material share a hue.
# Walls sit in the background, so give them two thirds of the foreground brightness.
$swatches = [ordered]@{
    'Amethyst|Purple|Violet|Argon|Nebula|Corrupt|Ebon|Shadow' = '9164BF'
    'Sapphire|Blue|Xenon|Cobalt|Mana|Vortex' = '5088D5'
    'Ruby|Red|Crim|Blood|Lesion|TNT|Scarlet' = 'CD4958'
    'Emerald|Green|Krypton|Ground|Grass|Jungle|Lily|Oasis|Plant|Vine|Seaweed|Cactus|Plantera' = '65B864'
    'Topaz|Yellow|Star|Gold|Amber|Honey|Bee|Hive|Gnome|Geyser|Lamp|Bulb|Container|Torch|Forbidden' = 'EDBB49'
    'White|Diamond|Marble|Cloud|Snow|Flinx|Silver|Shell|Cobweb' = 'DDE9F4'
    'Pink|Sakura|Cherry|Flamingo|Tulip|Fairy|Balloon|Party|Cake|Easter' = 'F292B1'
    'Lava|Hell|Ember|Solar|Fire|Orange|Copper|Brazier|Volcano|Rust' = 'EA7744'
    'Shimmer|Hallow|Pearl|Rainbow|Royal|Astra|Crystal|Pylon|Fey|Mystic' = 'C3A2EF'
    'Water|Reef|Ice|Cryo|Glass|Fish|Jelly|Bowl|Ocean|Jar|Stardust' = '64C7D4'
    'Obsidian|Granite|Spider|Void|Dark|Gothic|Ash|Noir|Lead' = '554F69'
    'Sand|Fossil|Bamboo|Parchment|Oats|Cattail|Harpy' = 'D9B774'
    'Wood|Tree|Log|Beam|Sign|Dirt|Mud|Table|Rack|Librar|Cage|Tiki|Poop|Brown|Anchor' = 'A4724F'
    'Moss|Mythril|Chlorophyte|Sprout|Sapling|Pine' = '7CAD84'
    'Wire|Logic|Plate|Iron|Metal|Grate|Cog|Conveyor|Mech|Machine|Sensor|Spike' = '96A9B7'
}
function Get-TerrainColor($symbol, $wall) {
    $rgb = '85808A'
    foreach ($pattern in $swatches.Keys) {
        if ($symbol -match $pattern) { $rgb = $swatches[$pattern]; break }
    }
    if ($wall) {
        $rgb = ([Convert]::FromHexString($rgb) | ForEach-Object { ([int]($_ * 2 / 3)).ToString('X2') }) -join ''
    }
    return "#$rgb"
}

function Terrain($kind, $first, $last) {
    $symbols = $ids["${kind}ID"]
    if ($symbols.Count -ne $last) { throw "Review the $kind ID range before changing the catalog." }
    foreach ($id in $first..$last) {
        $symbol = $symbols[$id]
        if (!$symbol) { throw "Missing $kind ID $id" }
        $label = $symbol -creplace '(?<=[a-z0-9])(?=[A-Z])|(?<=[a-zA-Z])(?=\d)', ' '
        $color = Get-TerrainColor $symbol ($kind -eq 'wall')
        $marker = if ($symbol -eq 'TeleportationPylon') { ' marker="Pylon"' } else { '' }
        "`t`t<$kind name=`"$label`" ${kind}Image=`"$id`" color=`"$color`" officialColor=`"$color`"$marker />"
    }
}

function Items {
    # Keep MoreTerra's legacy net IDs and the chest filter choices maintained in the app.
    $legacy = [xml]($text -replace '(?s)<!-- Generated items -->.*?<!-- End items -->', '')
    $used = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $existing = @{}
    foreach ($item in $legacy.data.items.item) {
        $existing[[int]($item.netId ?? $item.itemImage)] = $true
        [void]$used.Add($item.name)
    }
    $chest = @(
        2192,2195,2197,2198,2204,2219,2292,2322,2323,2325,2326,2329,2345,2348,2350,2351,2623,
        2766,2767,3017,3019,3068,3069,3084,3093,3199,3317,3360,3361,4055,4056,4061,4062,4066,
        4262,4263,4276,4281,4341,4345,4346,4404,4425,4426,4427,4429,4443,4450,4460,4551,4607,
        4737,4870,4915,4978,5007,5010,5011,5120,5226,5234,5254,5255,5258,5388,5465,5484,5485,
        5499,5500,5501,5502,5503,5504,5505,5506,5507,5508,5509,5515,5525,5528,5534,5629,5643,
        6153,6156,6165
    )
    if ($ids.ItemID.Count -ne 6195) { throw 'Review the item ID range before changing the catalog.' }
    foreach ($id in 1..6195) {
        if ($existing.ContainsKey($id)) { continue }
        $symbol = $ids.ItemID[$id]
        $label = $names[$symbol]
        if ($label -match '^\{\$ItemName\.(\w+)\}$') { $label = $names[$Matches[1]] }
        if (!$label) { $label = $symbol -creplace '(?<=[a-z])(?=[A-Z])', ' ' }
        if (!$label -or $label -match '[{}]') { throw "Missing name for item $id" }
        # The usable Ogre Mask is 3865, not its earlier unused namesake.
        if ($id -eq 3847 -or !$used.Add($label)) { $label += " ($id)" }
        $label = [Security.SecurityElement]::Escape($label) -replace '&apos;', "'" -replace '\xF1','&#241;'
        $filter = if ($id -in $chest) { ' foundIn="Chest"' } else { '' }
        "`t`t<item name=`"$label`"$filter itemImage=`"$id`" />"
    }
}

function Replace-Section($section, $lines) {
    $pattern = "(?s)<!-- Generated $section -->.*?<!-- End $section -->"
    if ([regex]::Matches($text, $pattern).Count -ne 1) { throw "Missing or duplicate $section section." }
    $block = "<!-- Generated $section -->`r`n" + ($lines -join "`r`n") + "`r`n`t`t<!-- End $section -->"
    $script:text = [regex]::Replace($text, $pattern, { $block })
}

Replace-Section tiles (Terrain tile 419 753)
Replace-Section walls (Terrain wall 225 366)
Replace-Section items (Items)
[void][xml]$text
if ($text -match '[^\x00-\x7f]') { throw 'Escape non-ASCII labels as XML character references.' }
[IO.File]::WriteAllText($path, $text)
