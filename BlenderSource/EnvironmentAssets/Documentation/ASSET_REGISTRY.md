# Environment asset registry

530 assets built by `BlenderSource/EnvironmentAssets/Python` (generated file, do not edit).

## GasStation/Refrigerators  (10)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `fridge_upright` | Upright glass-door drinks refrigerator (empty, for restocking) | 0.70 x 0.75 x 2.00 | 6928 (2492) | 12 | door - glass door opens on the right hinge (part door, 105 deg) | box x2 | ok |
| `fridge_upright_stocked` | Upright drinks refrigerator, fully stocked | 0.70 x 0.75 x 2.00 | 28852 (7212) | 15 | door - glass door opens (part door) | box x2 | ok |
| `fridge_double` | Double-door upright glass refrigerator 1.3 m (empty, for restocking) | 1.30 x 0.75 x 2.00 | 10038 (3610) | 12 | door_l, door_r - two glass doors open outwards from the centre (parts door_l hinged left, door_r hinged right, 105 deg) | box x3 | ok |
| `fridge_double_stocked` | Double-door upright drinks refrigerator 1.3 m, fully stocked | 1.30 x 0.75 x 2.00 | 40950 (10236) | 15 | door_l, door_r - two glass doors open (parts door_l, door_r) | box x3 | ok |
| `multideck_chiller` | Open multideck chiller 1.25 m with night blind (empty, for restocking) | 1.25 x 0.80 x 2.00 | 5876 (2114) | 15 | - - restock target: well deck and three shelves | box x1 | ok |
| `multideck_chiller_stocked` | Open multideck chiller 1.25 m, stocked with sandwiches, dairy and drinks | 1.25 x 0.80 x 2.00 | 27014 (6752) | 19 | - | box x1 | ok |
| `multideck_chiller_night` | Open multideck chiller 1.25 m with the night blind pulled down | 1.25 x 0.80 x 2.00 | 12680 (4564) | 19 | - | box x1 | ok |
| `chest_freezer` | Ice-cream chest freezer with two sliding glass lids (empty) | 1.56 x 0.72 x 0.92 | 5018 (1804) | 10 | lid_l, lid_r - glass lids slide sideways over each other (parts lid_l +0.66 m, lid_r -0.66 m along X) | box x3 | ok |
| `chest_freezer_stocked` | Ice-cream chest freezer, stocked with ice-cream boxes and frozen pizza | 1.56 x 0.72 x 0.92 | 11530 (4148) | 11 | lid_l, lid_r - glass lids slide sideways (parts lid_l, lid_r) | box x3 | ok |
| `countertop_cooler` | Countertop glass-door drinks cooler, stocked with cans | 0.43 x 0.49 x 0.72 | 9274 (3336) | 12 | door - glass door opens on the right hinge (part door, 105 deg) | box x2 | ok |

## GasStation/CoffeeStation  (26)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `coffee_machine` | Bean-to-cup self-service coffee machine | 0.41 x 0.52 x 0.73 | 9660 (3476) | 14 | - - touch screen / buttons start a brew; cup stands on the drip tray | box x1 | ok |
| `paper_cup_medium` | Paper coffee cup 3 dl with printed sleeve | 0.09 x 0.09 x 0.09 | 520 (0) | 1 | - - take a cup, put it under the machine | box x1 | ok |
| `paper_cup_small` | Paper coffee cup 2 dl with printed sleeve (size variant) | 0.08 x 0.08 x 0.08 | 520 (0) | 1 | - | box x1 | ok |
| `paper_cup_large` | Paper coffee cup 4 dl with printed sleeve (size variant) | 0.09 x 0.09 x 0.12 | 520 (0) | 1 | - | box x1 | ok |
| `paper_cup_togo` | Paper cup to go with sip lid, filled | 0.09 x 0.09 x 0.13 | 1100 (0) | 3 | lid - finished coffee: hand to the customer | box x2 | ok |
| `cup_dispenser` | Cup dispenser: three clear tubes with stacks of small, medium and large cups | 0.37 x 0.15 x 0.43 | 9914 (3569) | 4 | - - take a cup from the top of a stack (S / M / L) | box x1 | ok |
| `lid_dispenser` | Lid organiser with three stacks of cup lids and a straw bin | 0.36 x 0.13 x 0.16 | 5104 (1836) | 4 | - - take a lid for the cup | box x1 | ok |
| `condiment_caddy` | Condiment caddy: sugar sticks, creamer pots, stirrers and napkins | 0.30 x 0.20 x 0.16 | 5240 (1886) | 9 | - - customers help themselves; refill target | box x1 | ok |
| `napkin_dispenser` | Table-top napkin dispenser, steel, with a napkin pulled half out | 0.13 x 0.14 x 0.18 | 2496 (1248) | 4 | - - take a napkin | box x1 | ok |
| `milk_thermos` | Insulated milk jug with push lid and label | 0.17 x 0.12 x 0.26 | 1488 (0) | 4 | - - pour milk | box x1 | ok |
| `milk_fridge_mini` | Counter-top milk cooler for the coffee machine, glass door, two milk cartons | 0.26 x 0.40 x 0.43 | 3634 (1816) | 13 | door - door opens (part door, hinge on the right, 100 deg); swap the empty milk carton | box x2 | ok |
| `syrup_bottles` | Three syrup bottles with pumps in a steel rack | 0.30 x 0.11 x 0.32 | 2768 (1384) | 8 | pump0, pump1, pump2 - pump a shot of syrup (parts pump0..2 slide 15 mm) | box x4 | ok |
| `jar_biscuits` | Glass jar with butter biscuits, steel lid and price tag | 0.16 x 0.16 x 0.25 | 3956 (1978) | 5 | lid - lid lifts (part lid, 0.12 m); sell a biscuit | box x2 | ok |
| `jar_teabags` | Square clip-top glass jar with tea bags | 0.12 x 0.14 x 0.18 | 2082 (1040) | 9 | lid - lid flips back (part lid, hinge at the rear, 100 deg); take a tea bag | box x2 | ok |
| `tea_box_display` | Wooden tea display with boxes of herbal tea | 0.44 x 0.20 x 0.30 | 1122 (0) | 3 | - - take a tea box / tea bag | box x1 | ok |
| `hot_water_urn` | Hot-water urn 10 l with tap, sight gauge and warning label | 0.35 x 0.38 x 0.48 | 3240 (1620) | 10 | tap - tap lever (part tap, 55 deg) dispenses hot water for tea | box x2 | ok |
| `coffee_microwave` | Microwave oven with glass turntable | 0.48 x 0.42 x 0.29 | 5294 (1904) | 11 | door - door opens (part door, hinge on the left, 100 deg); heats a snack | box x2 | ok |
| `hotdog_roller_grill` | Hot-dog roller grill with sausages, glass guard, tongs and price sign | 0.54 x 0.40 x 0.46 | 4598 (2298) | 11 | - - take a sausage with the tongs; clean the grill at shift end (task) | box x1 | ok |
| `pastry_case` | Counter-top pastry display case with Gipfeli and Mutschli | 0.60 x 0.40 x 0.41 | 5732 (2060) | 12 | door - rear sliding door (part door, slides 0.27 m) - take a pastry with tongs | box x2 | ok |
| `coffee_counter_cabinet` | Coffee counter cabinet 1.2 m with two doors and a waste chute in the top | 1.22 x 0.64 x 0.90 | 7882 (2830) | 15 | door_l, door_r - doors open (parts door_l / door_r, 100 deg); used cups go down the chute (round cut-out on the right) | box x3 | ok |
| `coffee_waste_unit` | Waste unit for the coffee corner: push flap, cup hole in the top, service door | 0.52 x 0.64 x 0.95 | 3898 (1948) | 11 | door, flap - flap swings in (part flap, 45 deg); service door opens (part door, hinge on the left, 100 deg) to change the bag (task: empty bins) | box x3 | ok |
| `coffee_menu_board` | Chalk-style coffee menu and price board in a wooden frame | 0.70 x 0.05 x 0.98 | 1462 (0) | 7 | - | none x0 | ok |
| `drip_mat` | Rubber bar mat with nub field for the cup hand-over | 0.42 x 0.14 x 0.01 | 2792 (0) | 2 | - | none x0 | ok |
| `cup_carrier_tray` | Moulded-pulp carrier for four cups, two cups to go in it | 0.21 x 0.21 x 0.14 | 5912 (2128) | 3 | - - hand over several coffees at once | box x1 | ok |
| `cleaning_spray_cloth` | Trigger spray bottle of cleaner with a folded microfibre cloth | 0.25 x 0.13 x 0.24 | 1784 (0) | 6 | - - wipe the coffee counter (cleaning task) | box x1 | ok |
| `coffee_bean_bags` | Wooden crate with 1 kg bags of whole coffee beans (refill for the machine hopper) | 0.42 x 0.20 x 0.23 | 6422 (2310) | 7 | - - take a bag of beans (refill the coffee machine) | box x1 | ok |

## GasStation/Checkout  (33)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `pos_register` | POS cash register: touch terminal, cash drawer, customer display | 0.48 x 0.43 x 0.48 | 8828 (3176) | 13 | drawer - cash drawer slides open (part drawer, 0.30 m); screen shows the sale | box x2 | ok |
| `counter_straight` | Sales counter, straight module 1.2 m (Rigiblick green, laminate top) | 1.20 x 0.80 x 1.00 | 4242 (2120) | 11 | - - staff side (+Y) has open shelf compartments | box x1 | ok |
| `counter_end` | Sales counter, end module with customer bag shelf and lockable staff drawer | 1.20 x 0.80 x 1.00 | 5790 (2082) | 13 | drawer - staff drawer slides out to +Y (part drawer, 0.40 m, lockable) | box x2 | ok |
| `counter_corner` | Sales counter, corner module with chamfered outer corner and poster frame | 0.80 x 0.80 x 1.00 | 1350 (0) | 7 | - | box x1 | ok |
| `counter_staff_gate` | Staff gate: swing gate with lift-up counter flap between two posts | 0.90 x 0.80 x 1.00 | 2930 (1464) | 9 | flap, gate - gate swings to the staff side (part gate, hinge at -X post, 95 deg); flap lifts (part flap, hinge on the -X edge, 95 deg) | compound x4 | ok |
| `barcode_scanner` | Handheld barcode scanner in its stand, coiled cable | 0.14 x 0.26 x 0.26 | 4554 (2276) | 9 | gun - scanner gun lifts out of the stand (part gun); scan window is the red face | box x2 | ok |
| `card_terminal` | Card payment terminal with keypad on a swivel tilt stand | 0.11 x 0.19 x 0.18 | 2486 (1242) | 12 | - - customer pays here: keypad, card slot at the bottom edge, contactless on the screen | box x1 | ok |
| `receipt_printer` | Thermal receipt printer with paper tongue and a curled receipt | 0.15 x 0.23 x 0.25 | 2064 (982) | 8 | receipt - prints the receipt; tear it off (part receipt lifts away) | box x2 | ok |
| `receipt_spike` | Receipt spike with impaled till slips | 0.14 x 0.14 x 0.15 | 1036 (0) | 6 | - | none x0 | ok |
| `coin_tray` | Change dish with nubbed coin field and advert inlay | 0.20 x 0.16 x 0.02 | 2420 (1210) | 6 | - - change is handed over here | none x0 | ok |
| `counter_mat` | Counter mat with lottery advert (rubber backed) | 0.44 x 0.31 x 0.00 | 296 (0) | 2 | - | none x0 | ok |
| `lottery_stand` | Scratch-card stand: three acrylic tiers with invented lottery tickets | 0.38 x 0.21 x 0.42 | 3286 (1642) | 4 | - - sell a scratch card (take a ticket from a tier) | box x1 | ok |
| `tobacco_gantry` | Tobacco gantry behind the counter: stocked display with roller shutter on a base cabinet | 1.80 x 0.47 x 2.40 | 18642 (4660) | 15 | shutter - roller shutter (part shutter) pulls down 1.16 m to lock the tobacco away; packs are sold from the shelves | box x2 | ok |
| `impulse_display` | Counter display with lighters, chewing gum and caramel bars | 0.40 x 0.26 x 0.37 | 6402 (2304) | 14 | - - impulse buys: lighters, gum, bars | box x1 | ok |
| `tip_jar` | Tip jar with coins and a handwritten label | 0.09 x 0.09 x 0.15 | 3460 (1730) | 5 | - | box x1 | ok |
| `charity_box` | Charity collection box of an invented mountain-rescue charity | 0.12 x 0.09 x 0.19 | 3024 (1512) | 7 | - | box x1 | ok |
| `carrier_bag_stack` | Stack of flat paper carrier bags with Rigiblick print | 0.33 x 0.43 x 0.07 | 956 (0) | 4 | - - take a carrier bag for the customer | box x1 | ok |
| `bag_dispenser_hook` | Wall hook with a block of thin plastic bags and price card | 0.26 x 0.09 x 0.50 | 2060 (1030) | 6 | - - tear off a plastic bag | none x0 | ok |
| `cashier_stool` | Cashier's high swivel chair with foot ring, worn and taped seat | 0.53 x 0.50 x 1.05 | 4296 (2148) | 7 | - - sit down | compound x2 | ok |
| `counter_phone` | Desk telephone with handset, coiled cord and keypad | 0.25 x 0.29 x 0.11 | 5372 (1932) | 10 | handset - handset lifts (part handset); used for story calls | box x2 | ok |
| `pen_pot` | Pen pot with ballpoints, marker, scissors handle and a ruler | 0.09 x 0.08 x 0.18 | 2088 (1044) | 9 | - | box x1 | ok |
| `stapler` | Desk stapler | 0.16 x 0.04 x 0.06 | 948 (0) | 6 | - | none x0 | ok |
| `tape_dispenser` | Weighted tape dispenser with a roll of clear tape | 0.19 x 0.06 x 0.08 | 1120 (0) | 6 | - | none x0 | ok |
| `clipboard_checklist` | Clipboard with the night-shift checklist and a ballpoint | 0.23 x 0.33 x 0.03 | 968 (0) | 6 | - - read / tick the shift checklist | none x0 | ok |
| `note_pad` | Block of sticky notes with a hand-written note and a pencil | 0.13 x 0.19 x 0.03 | 276 (0) | 6 | - - read the note | none x0 | ok |
| `hand_sanitiser` | Hand sanitiser pump bottle | 0.07 x 0.07 x 0.21 | 1110 (0) | 4 | pump - pump (part pump slides 12 mm) | box x2 | ok |
| `age_check_sign` | Age-check sign 'Kein Alkohol unter 16 / 18' on stand-offs | 0.42 x 0.02 x 0.30 | 1242 (0) | 4 | - | none x0 | ok |
| `cctv_monitor` | Counter-top CCTV monitor showing a four-way camera split | 0.27 x 0.14 x 0.24 | 1800 (0) | 7 | - - look at the cameras (screen is the interaction target) | box x1 | ok |
| `panic_button` | Hold-up alarm button box for under the counter | 0.09 x 0.07 x 0.16 | 1350 (0) | 8 | button - press the alarm (part button, 8 mm) | none x0 | ok |
| `shop_key_board` | Key board with tagged keys on hooks | 0.36 x 0.03 x 0.22 | 4586 (2292) | 12 | - - take / return a key (WC, store room, pumps, car wash, office, yard gate) | none x0 | ok |
| `first_aid_box` | Wall-mounted first-aid cabinet | 0.31 x 0.13 x 0.40 | 2086 (1042) | 10 | door - door opens (part door, hinge on the left, 110 deg) | box x2 | ok |
| `pedal_bin_staff` | Steel pedal bin 20 l for behind the counter | 0.31 x 0.38 x 0.45 | 3116 (1558) | 8 | lid, liner - lid opens (part lid, hinge at the back, 80 deg); liner bucket lifts out to empty (part liner, 0.42 m up) | box x3 | ok |
| `tobacco_wall_cabinet` | Wall-mounted tobacco cabinet with sliding glass doors and lock | 1.00 x 0.24 x 0.82 | 7662 (2756) | 11 | door_l, door_r - sliding glass doors (parts door_l slides +X 0.46 m, door_r slides -X 0.46 m); lock on the right door | box x3 | ok |

## Apartment/LivingRoom  (28)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `sofa_two_seat` | Two-seat fabric sofa with loose cushions and a throw | 1.73 x 0.89 x 0.81 | 7120 (2562) | 5 | - | compound x4 | ok |
| `desk_simple` | Cheap desk: beech laminate top on black steel legs, one drawer, beer mat under a leg | 1.22 x 0.63 x 0.75 | 3594 (1796) | 8 | drawer - drawer slides (part drawer, 0.26 m) | compound x5 | ok |
| `chair_office_worn` | Worn swivel office chair, five-star base, torn seat edge | 0.60 x 0.60 x 1.01 | 6704 (2412) | 6 | - | compound x3 | ok |
| `desk_lamp` | Spring-arm desk lamp, black, slightly dusty | 0.16 x 0.39 x 0.38 | 1290 (0) | 6 | - - light source at the mouth of the shade | box x1 | ok |
| `headphones_stand` | Over-ear headphones on a wooden stand | 0.26 x 0.13 x 0.29 | 3116 (1558) | 6 | - | box x1 | ok |
| `game_controller` | Wired game controller | 0.19 x 0.21 x 0.06 | 2552 (1276) | 10 | - | none x0 | ok |
| `wifi_router` | Home internet router with three antennas, status LEDs and cables | 0.24 x 0.21 x 0.16 | 2666 (1332) | 11 | - - LED row on the front (5 green + 1 amber boxes) may blink | box x1 | ok |
| `tv_bench_set` | Flat-screen TV on a low black-brown bench with games console, set-top box and cables | 1.20 x 0.43 x 1.05 | 5212 (1858) | 16 | door_l, screen - TV: part screen is the display surface (Television.screen renderer); door_l opens -100 deg | compound x4 | ok |
| `coffee_table_stained` | Low coffee table, black-brown, ring-stained top, shelf with magazines | 0.90 x 0.50 x 0.40 | 846 (0) | 3 | - | compound x2 | ok |
| `pot_plant_healthy` | Large-leaved pot plant in a terracotta pot (the one thing that gets looked after) | 1.05 x 0.96 x 0.77 | 5534 (1992) | 4 | - | compound x1 | ok |
| `pot_plant_neglected` | Neglected pot plant: drooping yellow leaves, dry stems, fallen leaves | 0.46 x 0.38 x 0.33 | 3348 (1674) | 5 | - | compound x1 | ok |
| `bookshelf_flatpack` | White flat-pack bookshelf with books, binders, a board game, a plant and odds and ends | 0.80 x 0.28 x 1.92 | 7634 (2748) | 14 | - | box x1 | ok |
| `armchair_worn` | Old upholstered armchair with a sagging seat, worn arms and a blanket over the back | 0.85 x 0.89 x 0.91 | 7748 (2788) | 5 | - | compound x4 | ok |
| `floor_cushion` | Square floor cushion with a button, piping and a carrying loop | 0.63 x 0.58 x 0.19 | 2046 (1022) | 2 | - | box x1 | ok |
| `throw_blanket_folded` | Folded woollen throw with fringe | 0.45 x 0.36 x 0.12 | 3688 (1844) | 2 | - | box x1 | ok |
| `magazines_mail_stack` | Stack of mail and magazines: free paper, two magazines, reminder letters for flat 17 | 0.34 x 0.35 x 0.03 | 346 (0) | 2 | - | none x0 | ok |
| `pizza_box_stack` | Three delivery pizza boxes (Da Nonno Gino), the top one open with crusts | 0.39 x 0.47 x 0.45 | 1680 (0) | 6 | - | box x1 | ok |
| `bottles_cans_group` | Empties: beer bottles, energy cans, two crushed cans, a fallen bottle, caps | 0.51 x 0.39 x 0.24 | 3084 (1542) | 2 | - | box x1 | ok |
| `ashtray_full` | Full ashtray with butts and a disposable lighter | 0.20 x 0.13 x 0.04 | 2144 (1072) | 8 | - | none x0 | ok |
| `mug_coffee` | Yellow Rigiblick mug with cold coffee | 0.12 x 0.08 x 0.09 | 798 (0) | 3 | - | none x0 | ok |
| `plate_crumbs` | Dinner plate with crumbs, a crust and a knife | 0.26 x 0.26 x 0.03 | 1212 (0) | 5 | - | none x0 | ok |
| `power_strip_tangle` | Five-way power strip with plugs, a charger brick and a tangle of cables | 0.60 x 0.41 x 0.08 | 2786 (1392) | 6 | - - the rocker switch glows red | none x0 | ok |
| `moving_box` | Cardboard moving box, never unpacked, labelled by hand, flaps open | 0.74 x 0.63 x 0.48 | 2348 (1174) | 8 | - | box x1 | ok |
| `guitar_on_stand` | Acoustic guitar on a folding stand (strings a bit rusty) | 0.38 x 0.46 x 1.13 | 8726 (3140) | 10 | - | box x1 | ok |
| `space_heater` | Oil-filled electric radiator on castors with its cable | 0.47 x 0.26 x 0.61 | 8696 (3130) | 8 | - | box x1 | ok |
| `wall_shelf_trophies` | Wall shelf with a football trophy, medal, photos and game cases | 0.70 x 0.19 x 0.34 | 2700 (1348) | 10 | photo - part photo can be hidden (photo_at_station) | box x2 | ok |
| `waste_paper_basket` | Waste-paper basket with crumpled paper, one ball missed | 0.40 x 0.28 x 0.37 | 2396 (1198) | 3 | - | compound x1 | ok |
| `wall_clock` | Round quartz wall clock, black plastic case, domed glass, cream dial; hands are separate parts | 0.30 x 0.05 x 0.30 | 2504 (1184) | 8 | hand_hour, hand_minute, hand_second - Clock component: parts hand_hour, hand_minute, hand_second rotate about the dial axis (Blender +Y = into the wall); pivot = dial centre. Built showing 04:37:05 - zero the hands in Unity by subtracting those angles (138.5 / 222 / 30 deg) | none x0 | ok |

## GasStation/Office  (38)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `office_pc` | Office computer: 24 inch monitor, tower, keyboard, mouse | 0.79 x 0.55 x 0.48 | 11624 (4184) | 16 | - - use the computer (screen is the interaction target) | box x1 | ok |
| `desk_office` | Office desk 1.80 m with drawer pedestal, cable hole and modesty panel | 1.80 x 0.80 x 0.77 | 5082 (1828) | 10 | drawer1, drawer2, drawer3 - three drawers slide (parts drawer1..3, 0.38 m); things stand on top at z = 0.75 | compound x7 | ok |
| `chair_office_swivel` | Swivel office chair with worn fabric, armrests and five-star base | 0.63 x 0.62 x 0.98 | 6468 (2328) | 6 | - | compound x2 | ok |
| `chair_visitor` | Visitor chair: chrome tube frame, upholstered seat and back | 0.50 x 0.52 x 0.82 | 2084 (1042) | 3 | - | compound x2 | ok |
| `chair_stacking` | Stacking chair: moulded plastic shell on a steel tube frame | 0.47 x 0.48 x 0.81 | 2256 (1128) | 3 | - | compound x2 | ok |
| `office_desk_lamp` | Articulated desk lamp with weighted base | 0.17 x 0.48 x 0.45 | 1770 (0) | 7 | - - switch on/off (emissive bulb inside the shade; place a spot light at (0, -0.20, 0.36) pointing down) | box x1 | ok |
| `desk_phone` | Desk telephone with handset, coiled cord and keypad | 0.24 x 0.24 x 0.10 | 3906 (1952) | 6 | - - rings / can be answered (story) | box x1 | ok |
| `paper_trays` | Stacked letter trays with delivery note and printouts | 0.25 x 0.34 x 0.12 | 1812 (906) | 4 | - | box x1 | ok |
| `clipboard_handover` | Clipboard with the hand-written shift handover note | 0.24 x 0.32 x 0.02 | 614 (0) | 6 | - - read the handover note (HandoverNote target) | box x1 | ok |
| `desk_fan` | Desk fan with wire guard | 0.31 x 0.25 x 0.44 | 3496 (1748) | 4 | blades - switch; blades spin (part blades about Y) | box x2 | ok |
| `pc_monitor` | 24 inch office monitor on a tilt stand | 0.55 x 0.19 x 0.48 | 1950 (974) | 5 | - - screen shows the back-office UI (OfficeComputer) | box x1 | ok |
| `pc_tower` | Mid-tower office PC | 0.19 x 0.43 x 0.40 | 4110 (2054) | 12 | - | box x1 | ok |
| `pc_keyboard` | Full-size keyboard, every key modelled | 0.44 x 0.14 x 0.03 | 4696 (2348) | 3 | - | box x1 | ok |
| `pc_mouse` | Optical mouse with cable | 0.06 x 0.34 x 0.04 | 524 (0) | 4 | - | box x1 | ok |
| `cctv_monitor_wall` | CCTV wall: four surveillance monitors on a steel bracket | 1.02 x 0.15 x 0.71 | 6124 (2198) | 10 | screen1, screen2, screen3, screen4 - watch the cameras; the game renders the feeds onto parts screen1..screen4 (rectangular faces, UV 0..1) | box x5 | ok |
| `cctv_recorder` | CCTV network recorder with status LEDs | 0.39 x 0.29 x 0.06 | 3026 (1512) | 14 | - | box x1 | ok |
| `filing_cabinet` | Steel filing cabinet, three drawers with label holders | 0.46 x 0.64 x 1.02 | 4724 (2362) | 7 | drawer1, drawer2, drawer3 - drawers slide (parts drawer1..3, 0.42 m); drawer1 is the top one | box x4 | ok |
| `binder_row` | Row of lever-arch files with hand-labelled spines | 0.65 x 0.29 x 0.33 | 4016 (2008) | 10 | - | box x1 | ok |
| `wall_shelf_office` | Wall shelf on steel brackets, 1.20 m | 1.20 x 0.27 x 0.24 | 1124 (0) | 3 | - | compound x2 | ok |
| `printer_laser` | Laser printer with paper cassette and printed sheets in the output tray | 0.40 x 0.45 x 0.30 | 3410 (1704) | 9 | paper_tray - paper cassette slides out (part paper_tray, 0.25 m) | box x2 | ok |
| `wastepaper_basket` | Waste-paper basket with crumpled paper | 0.29 x 0.29 x 0.36 | 1872 (936) | 3 | - | box x1 | ok |
| `locker_bank_3` | Staff lockers, bank of three with vents, number plates and one padlock | 0.91 x 0.52 x 1.91 | 9242 (3326) | 12 | door1, door2, door3 - doors open on the left hinge (parts door1..door3, 110 deg); locker 3 (right) is the player's, locker 2 has a padlock | box x4 | ok |
| `safe_office` | Office safe with keypad, handle wheel and cash boxes inside | 0.51 x 0.56 x 0.60 | 5862 (2106) | 14 | door, wheel - door opens on the right hinge (part door, 115 deg); handle wheel turns (part wheel, about Y); keypad keys are separate boxes | box x3 | ok |
| `time_clock` | Time clock (punch clock) with card slot, display and keys | 0.24 x 0.13 x 0.32 | 1614 (0) | 12 | display - clock in / out (TimeClock); the display face is part 'display' (0.15 x 0.05 m LCD, the game writes the time onto it) | box x2 | ok |
| `timecard_rack` | Punch-card rack with the staff's time cards | 0.30 x 0.03 x 0.54 | 4020 (2002) | 4 | card3 - take your card (part card3 = R. GISLER slides up 0.12 m) | box x2 | ok |
| `key_cabinet` | Key cabinet with tagged keys on hook rails | 0.30 x 0.09 x 0.40 | 6306 (2270) | 13 | door - door opens on the left hinge (part door, 120 deg); keys hang on two rails inside | box x2 | ok |
| `first_aid_cabinet` | First-aid wall cabinet | 0.32 x 0.13 x 0.42 | 1592 (0) | 6 | door - door opens on the left hinge (part door, 110 deg); shelves with dressings inside | box x2 | ok |
| `office_fuse_box` | Electrical distribution board with breakers behind a smoked door | 0.42 x 0.13 x 0.62 | 8024 (2886) | 10 | door - door opens on the right hinge (part door, 120 deg); breakers are levers (story: power cut) | box x2 | ok |
| `noticeboard_cork` | Cork noticeboard with rota, notices and a hand-written note | 1.20 x 0.02 x 0.80 | 2194 (1096) | 10 | - - read the rota (Dienstplan, left) - Readable target | box x1 | ok |
| `whiteboard` | Whiteboard with marker tray, markers and eraser | 1.20 x 0.08 x 0.91 | 2686 (1342) | 11 | - | box x1 | ok |
| `office_calendar` | Wall calendar (December) with a mountain photo | 0.30 x 0.01 x 0.47 | 1012 (0) | 5 | - | none x0 | ok |
| `wall_clock_office` | Round office wall clock | 0.32 x 0.05 x 0.32 | 1402 (0) | 5 | hand_hour, hand_minute, hand_second - hands are parts (hand_hour, hand_minute, hand_second rotate about Y) so the game can show the shift time | none x0 | ok |
| `coat_hooks` | Coat rail with a hi-vis vest and a work jacket | 1.07 x 0.18 x 0.83 | 7388 (2658) | 9 | - | box x1 | ok |
| `network_router_switch` | Router and network switch with patch cables | 0.38 x 0.22 x 0.20 | 4178 (2088) | 16 | - | box x1 | ok |
| `fridge_mini` | Staff mini fridge with a pink post-it | 0.48 x 0.55 x 0.84 | 3120 (1560) | 14 | door - door opens on the right hinge (part door, 110 deg); shelves with staff food inside | box x2 | ok |
| `kettle_mug_set` | Break-corner tray: electric kettle, mugs, instant coffee and sugar | 0.42 x 0.30 x 0.24 | 3494 (1746) | 15 | - | box x1 | ok |
| `microwave_staff` | Staff microwave oven | 0.47 x 0.39 x 0.26 | 3014 (1506) | 9 | door - door opens on the left hinge (part door, 100 deg) | box x2 | ok |
| `ceiling_light_office` | Surface-mounted twin-tube office luminaire with louvre | 1.26 x 0.30 x 0.08 | 1504 (0) | 4 | - - light source: two emissive tubes (flicker / power cut) | none x0 | ok |

## GasStation/Shelves  (11)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `gondola_shelf` | Double-sided gondola shelf bay 1.25 m (empty, for restocking) | 1.25 x 0.89 x 1.76 | 5456 (1964) | 7 | - - restock target: five levels per side | box x1 | ok |
| `gondola_shelf_stocked` | Double-sided gondola shelf bay, fully stocked | 1.25 x 0.89 x 1.76 | 33300 (8286) | 12 | - | box x1 | ok |
| `wall_shelf_bay` | Wall shelf bay 1.0 m, five levels (empty, for restocking) | 1.00 x 0.47 x 2.20 | 3200 (1600) | 9 | - - restock target: five levels | box x1 | ok |
| `wall_shelf_bay_stocked` | Wall shelf bay 1.0 m, fully stocked (groceries) | 1.00 x 0.47 x 2.20 | 15416 (3838) | 14 | - | box x1 | ok |
| `gondola_endcap_promo` | Gondola end-cap promo display, stocked (cola, crisps, energy drinks) | 0.88 x 0.47 x 1.76 | 14170 (5092) | 14 | - | box x1 | ok |
| `pegboard_bay` | Pegboard hook bay 1.0 m with hanging blister packs and bags | 1.00 x 0.30 x 2.20 | 19364 (4798) | 16 | - | box x1 | ok |
| `dump_bin_wire` | Wire dump bin on castors with loose bargain sweets and a price sign | 0.63 x 0.66 x 1.16 | 7508 (2658) | 7 | - | box x1 | ok |
| `magazine_rack` | Magazine and newspaper rack: four magazine tiers, two newspaper stacks | 0.90 x 0.42 x 1.50 | 3472 (1736) | 9 | - - examine the newspapers (front page of the Rigi Kurier) | box x1 | ok |
| `impulse_shelf_low` | Low impulse shelf with chocolate, bars and chewing gum on sloping trays | 0.80 x 0.40 x 1.05 | 9424 (3392) | 9 | - | box x1 | ok |
| `spinner_rack_postcards` | Postcard spinner rack with lake-region postcards | 0.44 x 0.44 x 1.80 | 4132 (2066) | 6 | spinner - the rack turns (part spinner, about the pole) | box x2 | ok |
| `shelf_divider_kit` | Shelf-edge kit 1.0 m: price rail, clear front riser, four dividers, promo wobbler | 1.00 x 0.34 x 0.14 | 1936 (968) | 5 | - | none x0 | ok |

## Apartment/Bedroom  (19)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `bed_single` | Single bed, pine frame with slatted headboard, rumpled duvet and dented pillow | 1.09 x 2.08 x 0.95 | 8024 (2888) | 7 | - - sleep (Bed component on the root; wake point on the +X side) | compound x2 | ok |
| `bedside_table` | Bedside table, beech laminate, one drawer and an open shelf | 0.40 x 0.40 x 0.50 | 2336 (1168) | 6 | drawer - drawer slides (part drawer, 0.22 m) | box x2 | ok |
| `alarm_clock_radio` | Clock radio with red LED digits | 0.18 x 0.12 x 0.07 | 2020 (1010) | 8 | - - ClockInteractable target (shows the time) | box x1 | ok |
| `bedside_lamp` | Small bedside lamp, ceramic base, fabric shade, cord switch | 0.21 x 0.25 x 0.36 | 1366 (0) | 7 | - - light source inside the shade (z = 0.25) | box x1 | ok |
| `wardrobe_two_door` | Flat-pack wardrobe, two doors, hanging rail with clothes, shelf with folded clothes | 1.00 x 0.61 x 1.95 | 17434 (4356) | 14 | door_l, door_r - doors swing open (parts door_l -110 deg, door_r +110 deg) | box x3 | ok |
| `chest_of_drawers` | Pine chest of three drawers, a sock caught in the middle drawer | 0.80 x 0.45 x 0.95 | 6048 (2174) | 9 | drawer1, drawer2, drawer3 - drawers slide (parts drawer1..3, 0.28 m) | box x4 | ok |
| `laundry_basket` | Slatted plastic laundry basket, overflowing | 0.51 x 0.48 x 0.68 | 5192 (1868) | 6 | - | box x1 | ok |
| `clothes_pile_floor` | Clothes dropped on the floor: hoodie, jeans, T-shirt, socks | 1.29 x 1.13 x 0.14 | 10976 (3950) | 8 | - | none x0 | ok |
| `drying_rack_laundry` | Winged clothes drying rack with laundry | 1.72 x 0.59 x 1.08 | 7520 (2706) | 9 | - | compound x2 | ok |
| `sneakers_pair` | Pair of worn canvas sneakers, one tipped over | 0.39 x 0.28 x 0.14 | 7748 (2788) | 5 | - | none x0 | ok |
| `work_shoes_pair` | Pair of black work boots with thick soles | 0.24 x 0.29 x 0.20 | 9396 (3382) | 5 | - | none x0 | ok |
| `backpack` | Slumped day backpack with a bottle in the side pocket | 0.36 x 0.26 x 0.48 | 3664 (1832) | 7 | - | box x1 | ok |
| `phone_charger_cable` | Phone charger: plug adapter and a coiled cable on the floor | 0.38 x 0.24 x 0.02 | 1564 (0) | 4 | - | none x0 | ok |
| `floor_lamp` | Floor lamp with a crooked drum shade and foot switch | 0.39 x 0.39 x 1.58 | 2278 (1138) | 9 | - - light source inside the shade (z = 1.38) | compound x3 | ok |
| `rug_cheap` | Cheap woven rug with a worn pattern, fringe and a kicked-up corner | 1.66 x 1.10 x 0.07 | 5712 (2056) | 2 | - | none x0 | ok |
| `poster_band` | Band tour poster (NEBELHORN), taped to the wall, one corner loose | 0.45 x 0.03 x 0.62 | 1196 (0) | 3 | - | none x0 | ok |
| `picture_mountain_framed` | Framed mountain-and-lake print, hanging slightly crooked | 0.52 x 0.02 x 0.40 | 1162 (0) | 7 | - | none x0 | ok |
| `calendar_wall` | Wall calendar (bin collection calendar, December) on a nail | 0.30 x 0.01 x 0.47 | 1202 (0) | 4 | - - ExamineInteractable target (the 'Abfuhrkalender') | none x0 | ok |
| `mirror_full_length` | Full-length wall mirror in a thin black frame | 0.42 x 0.02 x 1.42 | 1082 (0) | 5 | - | none x0 | ok |

## Apartment/Entrance  (15)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `apartment_keys` | Key ring: flat key, building key, scooter key and a green Rigiblick fob | 0.09 x 0.14 x 0.01 | 1942 (970) | 6 | - - THE pickup item (BelongingPickup Belongings.Keys); add a generous trigger collider in Unity | box x1 | ok |
| `key_hook_board` | Wooden key board with four brass hooks, a ledge with letters and a spare key | 0.30 x 0.05 x 0.27 | 2968 (1484) | 9 | - | box x1 | ok |
| `coat_rack_jackets` | Wall coat rack: quilted winter jacket with hood, rain jacket, scarf and beanie | 1.05 x 0.17 x 0.82 | 13066 (4702) | 11 | - | box x1 | ok |
| `shoe_rack_shoes` | Two-tier metal shoe rack with trainers, work boots and slippers | 0.64 x 0.29 x 0.51 | 21852 (5462) | 15 | - | box x1 | ok |
| `doormat_text` | Coir doormat with rubber edge, printed GRÜEZI | 0.60 x 0.40 x 0.02 | 1010 (0) | 3 | - | none x0 | ok |
| `umbrella_stand` | Metal umbrella stand with two umbrellas | 0.27 x 0.30 x 0.93 | 2396 (1198) | 7 | - | compound x2 | ok |
| `hallway_mirror` | Round hallway mirror in a brass frame with a reminder note stuck to it | 0.52 x 0.02 x 0.56 | 1738 (0) | 5 | - | none x0 | ok |
| `console_shelf_mail` | Slim hallway shoe cabinet / console with a coin bowl, mail and a pen | 0.60 x 0.33 x 0.95 | 3282 (1640) | 10 | flap1, flap2 - two tilt-out flaps (parts flap1, flap2: 38 deg about X at the bottom edge); the keys lie in the bowl | box x3 | ok |
| `intercom_handset` | Yellowed door intercom with handset, coiled cord and door-opener button | 0.09 x 0.06 x 0.33 | 3050 (1524) | 7 | handset - ExamineInteractable target; part handset lifts off (slide 0.06 out, 0.03 up) | box x2 | ok |
| `fuse_box` | Old fuse box: grey steel cabinet with six screw fuses, main switch and a hand-written circuit list | 0.31 x 0.11 x 0.47 | 5898 (2122) | 13 | door - door swings open (part door, -110 deg, hinge left); ExamineInteractable target | box x2 | ok |
| `ceiling_lamp_glass` | Ceiling pendant: cord, brass gallery and a frosted glass shade with a bulb | 0.35 x 0.34 x 0.41 | 1852 (926) | 4 | - - light source at z = -0.33 (Light_Main) | none x0 | ok |
| `ceiling_bulb_bare` | Bare bulb on a short cord, paint-spattered lamp holder | 0.09 x 0.10 x 0.23 | 788 (0) | 5 | - - light source at z = -0.19 (Light_Hall) | none x0 | ok |
| `scooter_helmet_hook` | Open-face scooter helmet with visor on a wall holder, gloves below | 0.26 x 0.34 x 0.41 | 6754 (2430) | 9 | - | box x1 | ok |
| `work_uniform_hanger` | Rigiblick work polo on a hanger, name badge and lanyard, ready for the shift | 0.83 x 0.11 x 0.76 | 4952 (2476) | 9 | - - ExamineInteractable target ('work vest') | none x0 | ok |
| `key_bowl` | Hand-thrown pottery bowl with coins, lip balm, hair tie and a receipt (the keys go in here) | 0.18 x 0.17 x 0.06 | 2156 (1078) | 9 | - | box x1 | ok |

## Apartment/Kitchen  (33)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `kitchen_base_cabinet` | Kitchen base unit 0.6 m, white laminate door, worktop | 0.60 x 0.63 x 0.95 | 3364 (1682) | 11 | door - door opens on the left hinge (part door, -105 deg) | box x2 | ok |
| `kitchen_drawer_unit` | Kitchen drawer base unit 0.3 m, three drawers | 0.30 x 0.63 x 0.95 | 9648 (3468) | 16 | drawer1, drawer2, drawer3 - drawers slide 0.40 m (parts drawer1 top .. drawer3 bottom); cutlery tray in drawer1 | box x4 | ok |
| `kitchen_sink_unit` | Sink unit 0.8 m: stainless top with bowl and drainer, mixer tap, two doors | 0.80 x 0.63 x 1.14 | 6976 (2508) | 11 | door_l, door_r, lever - tap lever (part lever, tilts -28 deg about X); doors (parts door_l -105 deg, door_r +105 deg) | box x4 | ok |
| `kitchen_wall_cabinet` | Kitchen wall cabinet 0.55 m with crockery | 0.55 x 0.37 x 0.70 | 5064 (1820) | 10 | door - door opens on the left hinge (part door, -105 deg); crockery inside | box x2 | ok |
| `cooker_freestanding` | Free-standing electric cooker: four cast plates, oven with glass door | 0.60 x 0.65 x 0.92 | 9090 (3268) | 16 | knob1, knob2, knob3, knob4, knob5, oven_door - oven door folds down (part oven_door, +88 deg about X at the bottom edge); knobs are parts knob1..knob5 (turn about Y) | box x7 | ok |
| `extractor_hood` | Wall extractor hood 0.6 m with duct, grease filter and lamps | 0.60 x 0.48 x 0.70 | 3444 (1722) | 10 | - - slide switches on the front (fan, light) - decoration; lamps are emissive | box x1 | ok |
| `fridge_freezer_flat` | Fridge with freezer compartment (old, white), magnets, menu and shopping list on the door | 0.55 x 0.63 x 1.45 | 10926 (3930) | 25 | door, door_freezer - fridge door (part door, +110 deg, hinge on the right edge), freezer door (part door_freezer, +110 deg); food sits on the shelves | box x3 | ok |
| `microwave_oven` | Microwave oven with dial controls | 0.46 x 0.41 x 0.27 | 5546 (1994) | 11 | dial_power, dial_time, door - door opens on the left hinge (part door, -100 deg); dials are parts dial_power, dial_time (turn about Y) | box x4 | ok |
| `kitchen_table_small` | Small two-person kitchen table, laminate top, beech legs | 0.75 x 0.75 x 0.74 | 2568 (1284) | 6 | - | compound x2 | ok |
| `chair_kitchen_wood` | Wooden kitchen chair with slatted back and tied seat pad | 0.41 x 0.46 x 0.86 | 2760 (1380) | 2 | - - sit | compound x2 | ok |
| `chair_folding` | Folding chair, steel tube with slatted beech seat | 0.43 x 0.50 x 0.79 | 2088 (1044) | 4 | - - sit | compound x2 | ok |
| `pedal_bin` | Pedal bin 20 l with hinged lid and bin liner | 0.30 x 0.36 x 0.42 | 1520 (0) | 5 | lid, pedal - lid opens (part lid, -75 deg about X at the rear hinge); pedal is part pedal (+12 deg) | box x3 | ok |
| `rubbish_bag_tied` | Full 35 l rubbish bag, tied, waiting to go down | 0.37 x 0.38 x 0.51 | 1170 (0) | 2 | - | box x1 | ok |
| `recycling_corner` | Recycling: crate of empty glass bottles and a paper bag of PET | 0.72 x 0.30 x 0.40 | 7136 (2568) | 4 | - | box x1 | ok |
| `kettle_electric` | Electric jug kettle on its base, white plastic | 0.24 x 0.16 x 0.24 | 1644 (0) | 7 | - - boil water (switch at the handle glows) | box x1 | ok |
| `coffee_maker_filter` | Filter coffee maker with glass carafe, yesterday's coffee | 0.20 x 0.25 x 0.33 | 2232 (1116) | 10 | - - brew / pour coffee (carafe on the hot plate) | box x1 | ok |
| `toaster_two_slice` | Two-slice toaster with a slice left in it | 0.32 x 0.21 x 0.22 | 2436 (1164) | 7 | lever - push the lever down (part lever, slides 0.055 m down) | box x2 | ok |
| `dish_rack` | Wire dish rack on a drip tray with plates, glasses and cutlery | 0.44 x 0.32 x 0.29 | 3738 (1868) | 6 | - | box x1 | ok |
| `dirty_dishes` | Stack of unwashed dishes: plates, bowl, glasses, mug, cutlery | 0.33 x 0.34 x 0.16 | 2468 (1234) | 10 | - - examine ('You'll wash them tomorrow.') | box x1 | ok |
| `frying_pan` | Non-stick frying pan with old oil and a wooden spatula | 0.49 x 0.27 x 0.08 | 1452 (0) | 7 | - | box x1 | ok |
| `saucepan_lidded` | Stainless saucepan with lid, cold pasta water inside | 0.35 x 0.18 x 0.15 | 1172 (0) | 4 | lid - lift the lid (part lid, slides 0.15 m up) | box x2 | ok |
| `chopping_board_bread` | Chopping board with half a loaf, two slices and the bread knife | 0.36 x 0.24 x 0.10 | 3874 (1936) | 5 | - - eat a slice of bread | box x1 | ok |
| `utensil_jar` | Stoneware jar with cooking utensils: wooden spoon, spatula, whisk, ladle | 0.13 x 0.14 x 0.33 | 1996 (998) | 6 | - | box x1 | ok |
| `mug_rigi` | The player's own mug: yellow souvenir mug from the Rigi | 0.12 x 0.08 x 0.09 | 776 (0) | 4 | - - FamiliarityProp target (mug_at_station) | box x1 | ok |
| `crockery_set` | Clean crockery: stack of plates with bowls, two mugs, three glasses | 0.50 x 0.26 x 0.12 | 2896 (1448) | 4 | - | box x1 | ok |
| `fruit_bowl` | Fruit bowl: two apples, an orange, bananas past their best | 0.30 x 0.30 x 0.11 | 1692 (0) | 9 | - - eat an apple | box x1 | ok |
| `dish_soap_sponge` | Washing-up kit: dish soap, sponge, dish brush | 0.24 x 0.13 x 0.22 | 1074 (0) | 7 | - | box x1 | ok |
| `tea_towel_hooks` | Hook rail with a hanging tea towel and a pot holder | 0.36 x 0.05 x 0.55 | 4880 (2440) | 6 | - | none x0 | ok |
| `wall_clock_kitchen` | Round kitchen wall clock, red plastic rim | 0.29 x 0.04 x 0.29 | 994 (0) | 5 | hand_hour, hand_minute, hand_second - hands are parts hand_hour, hand_minute, hand_second (turn about Y, pivot in the middle) | none x0 | ok |
| `spice_rack` | Wooden wall spice rack with nine jars | 0.36 x 0.07 x 0.30 | 4270 (2134) | 15 | - | box x1 | ok |
| `paper_towel_holder` | Kitchen roll on a wooden stand, one sheet half torn off | 0.19 x 0.17 x 0.30 | 1252 (0) | 4 | - | box x1 | ok |
| `kitchen_shelf_food` | Wall shelf with dry food: cereal, pasta, instant noodles, coffee | 0.80 x 0.22 x 0.48 | 1756 (0) | 6 | - - food pickups stand on the board (top at z = 0.20) | box x1 | ok |
| `note_shopping_list` | Handwritten shopping list under a magnet, with an old receipt | 0.10 x 0.01 x 0.16 | 206 (0) | 4 | - | none x0 | ok |

## Apartment/Bathroom  (21)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `toilet_wc` | Close-coupled WC with cistern, seat and lid | 0.40 x 0.71 x 0.81 | 2892 (1446) | 5 | flush, lid, seat - seat (part seat, -95 deg about X at the rear hinge) and lid (part lid, -100 deg); flush button on the cistern (part flush, slides 6 mm down) | compound x5 | ok |
| `wash_basin_pedestal` | Wash basin on a pedestal with mixer tap, plug and chain | 0.56 x 0.44 x 0.99 | 3866 (1932) | 7 | lever - tap lever (part lever, -28 deg about X); water runs into the bowl at (0, 0.05, 0.80) | compound x3 | ok |
| `mirror_cabinet` | Mirror cabinet with two mirror doors, medicines and toiletries inside | 0.55 x 0.15 x 0.60 | 3354 (1676) | 14 | door_l, door_r - doors (parts door_l -105 deg, door_r +105 deg); the mirror fronts are the 'look in the mirror' target | box x3 | ok |
| `bathtub_shower` | Enamel bathtub 1.70 m with rim mixer, shower hose and hand shower | 1.70 x 0.75 x 0.83 | 5244 (1882) | 12 | handle_cold, handle_hot, water - water surface is its own part (part water, slides 0.30 m down = drained; hide or show it); mixer handles are parts handle_hot / handle_cold (turn about Y) | compound x8 | ok |
| `shower_curtain_rail` | Shower curtain on a chrome rail, half drawn, mildew at the hem | 1.75 x 0.13 x 1.47 | 6916 (2488) | 4 | - | none x0 | ok |
| `bath_mat` | Terry bath mat, rumpled, one corner turned up | 0.70 x 0.45 x 0.04 | 1352 (0) | 2 | - | none x0 | ok |
| `towel_rail_towels` | Chrome towel rail with a bath towel and a hand towel | 0.66 x 0.10 x 0.60 | 4992 (2496) | 3 | - | box x1 | ok |
| `bathrobe_hook` | Bathrobe hanging on a wall hook | 0.57 x 0.20 x 1.16 | 5708 (2054) | 3 | - | none x0 | ok |
| `washing_machine` | Front-loading washing machine with detergent box and softener on top | 0.60 x 0.62 x 1.11 | 6114 (2196) | 18 | dial, door, drawer - porthole door (part door, -110 deg, hinge on the left), detergent drawer (part drawer, slides 0.18 m), programme dial (part dial, about Y) | box x4 | ok |
| `towel_radiator` | Ladder towel radiator with thermostat valve, hand towel over a rung | 0.51 x 0.12 x 1.22 | 3624 (1812) | 4 | - | box x1 | ok |
| `toothbrush_mug` | Tooth mug with two brushes and a squeezed toothpaste tube | 0.16 x 0.14 x 0.20 | 1598 (0) | 5 | - | box x1 | ok |
| `soap_set` | Liquid soap pump and a soap dish with a worn bar | 0.19 x 0.08 x 0.17 | 1256 (0) | 6 | - | box x1 | ok |
| `shampoo_bottles` | Shampoo, shower gel and an empty conditioner bottle for the tub rim | 0.41 x 0.07 x 0.21 | 740 (0) | 7 | - | box x1 | ok |
| `toilet_roll_holder` | Chrome toilet roll holder with a roll, sheets hanging | 0.15 x 0.13 x 0.23 | 828 (0) | 4 | - | none x0 | ok |
| `toilet_paper_pack` | Opened pack of toilet rolls with two loose rolls | 0.37 x 0.24 x 0.31 | 2962 (1480) | 4 | - | box x1 | ok |
| `toilet_brush` | Toilet brush in its holder | 0.12 x 0.12 x 0.40 | 680 (0) | 3 | - | box x1 | ok |
| `bathroom_bin` | Small swing-lid bathroom bin | 0.19 x 0.19 x 0.29 | 1128 (0) | 4 | lid - swing lid (part lid, +-60 deg about X through the top) | box x2 | ok |
| `cleaning_bucket` | Cleaning bucket with a cloth over the rim, bath cleaner and limescale gel | 0.47 x 0.33 x 0.28 | 2586 (1292) | 8 | - | box x1 | ok |
| `bathroom_scales` | Mechanical bathroom scales with dial window | 0.30 x 0.30 x 0.05 | 1602 (0) | 7 | - - step on (decoration; the needle is fixed) | box x1 | ok |
| `cosmetics_shelf` | Glass shelf with toiletries: deodorant, cream, aftershave, comb | 0.45 x 0.13 x 0.20 | 2138 (1068) | 11 | - | box x1 | ok |
| `hair_dryer` | Hair dryer with cable and plug, lying on its side | 0.39 x 0.32 x 0.08 | 1792 (0) | 5 | - | box x1 | ok |

## Architecture  (38)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `door_interior_flat` | Interior flush door 0.80 x 2.00 m with lined frame and lever handle | 0.95 x 0.22 x 2.08 | 3360 (1680) | 6 | leaf - leaf swings 100 deg about the left hinge (part leaf) | compound x4 | ok |
| `door_interior_flat_085` | Interior flush door 0.85 x 2.00 m (flat: hall to main room) | 1.00 x 0.22 x 2.08 | 3360 (1680) | 6 | leaf - leaf swings 100 deg (part leaf) | compound x4 | ok |
| `door_interior_flat_075` | Interior flush door 0.75 x 2.00 m (flat: bathroom) | 0.90 x 0.22 x 2.08 | 3360 (1680) | 6 | leaf - leaf swings 100 deg (part leaf) | compound x4 | ok |
| `door_frame_only` | Lined door frame 0.80 x 2.00 m without a leaf (open passage) | 0.95 x 0.18 x 2.08 | 1728 (0) | 2 | - | compound x3 | ok |
| `door_steel_fire` | Steel fire door 1.00 x 2.10 m with steel frame, closer and kick plates | 1.12 x 0.25 x 2.16 | 4074 (2036) | 10 | leaf - leaf swings 100 deg about the left hinge (part leaf) | compound x4 | ok |
| `door_steel_fire_090` | Steel fire door 0.90 x 2.10 m | 1.02 x 0.25 x 2.16 | 4074 (2036) | 10 | leaf - leaf swings 100 deg (part leaf) | compound x4 | ok |
| `door_steel_fire_080` | Steel fire door 0.80 x 2.10 m | 0.92 x 0.25 x 2.16 | 4074 (2036) | 10 | leaf - leaf swings 100 deg (part leaf) | compound x4 | ok |
| `entrance_door_apartment` | Flat entrance door no. 17: veneered leaf, peephole, number plate, lock, deadbolt and chain | 1.05 x 0.24 x 2.08 | 5924 (2130) | 10 | chain, leaf - leaf swings 95 deg into the flat about the left hinge (part leaf); chain = part chain (unhook: turn 80 deg) | compound x5 | ok |
| `window_casement` | PVC window 1.20 x 1.30 m: fixed light, opening sash, sill board, handle | 1.34 x 0.41 x 1.33 | 2784 (1392) | 6 | sash - right sash opens 95 deg into the room (part sash, hinge on the right jamb) | compound x3 | ok |
| `window_casement_180` | PVC window 1.80 x 1.30 m (the flat's main window) | 1.94 x 0.41 x 1.33 | 2784 (1392) | 6 | sash - right sash opens 95 deg into the room (part sash) | compound x3 | ok |
| `skirting_board` | Skirting board, oak, 1 m piece | 1.00 x 0.02 x 0.08 | 236 (0) | 3 | - | none x0 | ok |
| `skirting_corner` | Skirting board inner corner piece (two 0.25 m legs) | 0.25 x 0.25 x 0.08 | 352 (0) | 2 | - | none x0 | ok |
| `ceiling_tile` | Suspended ceiling tile 0.6 x 0.6 m with T-grid | 0.60 x 0.60 x 0.02 | 346 (0) | 3 | - | none x0 | ok |
| `ceiling_tile_stained` | Suspended ceiling tile with water stains | 0.60 x 0.60 x 0.02 | 346 (0) | 3 | - | none x0 | ok |
| `wall_tile_panel` | Ceramic wall tiles, 1 x 1 m panel of 15 cm tiles with grout | 1.00 x 0.01 x 1.00 | 1608 (0) | 3 | - | none x0 | ok |
| `threshold_strip` | Aluminium threshold / floor transition strip 0.9 m | 0.90 x 0.04 x 0.01 | 244 (0) | 3 | - | none x0 | ok |
| `cable_trunking` | PVC cable trunking, 1 m piece with joint cover and cable outlet | 1.00 x 0.02 x 0.07 | 744 (0) | 4 | - | none x0 | ok |
| `cable_trunking_corner` | PVC cable trunking, flat 90 degree corner | 0.14 x 0.03 x 0.14 | 540 (0) | 2 | - | none x0 | ok |
| `wall_socket_t13` | Swiss wall socket, type 13 style, three round pins | 0.09 x 0.02 x 0.09 | 1120 (0) | 3 | - | none x0 | ok |
| `light_switch` | Rocker light switch | 0.09 x 0.02 x 0.09 | 1116 (0) | 3 | rocker - rocker tilts 7 deg (part rocker); LightSwitch target | box x2 | ok |
| `fire_alarm_call_point` | Manual fire alarm call point | 0.09 x 0.05 x 0.09 | 1038 (0) | 5 | - - examine / press (story trigger) | box x1 | ok |
| `thermostat_wall` | Room thermostat with dial | 0.09 x 0.04 x 0.09 | 1330 (0) | 4 | dial - dial turns (part dial, 270 deg) | box x2 | ok |
| `vent_grille` | Ventilation grille with louvres and dust | 0.26 x 0.02 x 0.26 | 1492 (0) | 4 | - | none x0 | ok |
| `radiator_panel` | Panel radiator 1.0 m with thermostatic valve and pipes | 1.16 x 0.11 x 0.63 | 6552 (2358) | 6 | - | box x1 | ok |
| `radiator_panel_140` | Panel radiator 1.4 m (under the flat's window) | 1.56 x 0.11 x 0.63 | 7872 (2832) | 6 | - | box x1 | ok |
| `pendant_lamp` | Pendant ceiling lamp: cord, metal shade, bulb | 0.38 x 0.38 x 0.71 | 1548 (0) | 6 | - | none x0 | ok |
| `bare_bulb_cord` | Bare bulb on a cord | 0.09 x 0.09 x 0.50 | 920 (0) | 4 | - | none x0 | ok |
| `curtain_rail_curtains` | Curtain rail with a pair of drawn-back curtains | 2.22 x 0.12 x 1.66 | 4896 (2448) | 5 | - | none x0 | ok |
| `roller_blind` | Roller blind, half lowered, with bead chain | 1.30 x 0.07 x 0.86 | 1426 (0) | 5 | fabric - fabric part (pivot on the roller): scale Z to raise or lower | none x0 | ok |
| `letterbox_block` | Letterbox block for eight flats (11 - 18) with parcel compartments | 1.14 x 0.31 x 0.88 | 8624 (3096) | 7 | door_11, door_12, door_13, door_14, door_15, door_16, door_17, door_18 - eight doors door_11 .. door_18 (hinge left, 100 deg); the player's box is 17 | box x9 | ok |
| `heating_pipes` | Exposed heating flow / return pipes, 1 m run with wall clips and a coupling | 1.00 x 0.06 x 0.12 | 2576 (1288) | 3 | - | none x0 | ok |
| `conduit_junction` | Grey electrical conduit with junction box and riser, 1 m | 1.00 x 0.05 x 0.30 | 1768 (0) | 5 | - | none x0 | ok |
| `stair_railing` | Staircase landing railing, 1 m: steel balusters, oak handrail | 1.00 x 0.10 x 0.94 | 2032 (1016) | 3 | - | box x1 | ok |
| `stair_railing_flight` | Staircase railing for a flight: 1.2 m run, 0.70 m rise | 1.21 x 0.10 x 1.64 | 2076 (1038) | 3 | - | box x1 | ok |
| `gutter_section` | Half-round titanium-zinc gutter, 1 m piece with hangers, joint and outlet | 1.00 x 0.17 x 0.24 | 2108 (1054) | 4 | - | none x0 | ok |
| `downpipe_section` | Rain downpipe 2 m with wall brackets, socket and cast-iron ground boot | 0.13 x 0.15 x 2.00 | 2332 (1166) | 4 | - | box x1 | ok |
| `roof_drip_flashing` | Eaves drip flashing, 1 m: flange under the membrane, fascia face, kicked drip | 1.00 x 0.14 x 0.11 | 664 (0) | 4 | - | none x0 | ok |
| `parapet_coping` | Flat-roof parapet coping, 1 m: sloped cap with drip edges on both sides | 1.00 x 0.37 x 0.07 | 460 (0) | 3 | - | none x0 | ok |

## GasStation/Exterior  (43)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `fuel_pump` | Fuel dispenser, two sides, three grades (Bleifrei 95 / 98 / Diesel) | 1.16 x 0.79 x 2.17 | 21972 (5492) | 22 | nozzle1, nozzle2, nozzle3, nozzle4, nozzle5, nozzle6 - six nozzles nozzle1..3 (front, -Y) and nozzle4..6 (back): pivot in the boot, tilt out 35 deg or detach to the hand; display + payment terminal on both sides | compound x7 | ok |
| `fuel_pump_2` | Fuel dispenser number 2 (same model, own number plates) | 1.16 x 0.79 x 2.17 | 21972 (5492) | 22 | nozzle1, nozzle2, nozzle3, nozzle4, nozzle5, nozzle6 - as fuel_pump | compound x7 | ok |
| `pump_island` | Pump island kerb with rounded ends, steel edge and yellow noses | 5.52 x 1.22 x 0.21 | 5432 (1954) | 6 | - | box x1 | ok |
| `bollard_steel` | Steel protection bollard, yellow with reflective bands | 0.20 x 0.20 x 1.00 | 1484 (0) | 4 | - | box x1 | ok |
| `bollard_hoop` | Hoop barrier protecting the pump island end | 0.96 x 0.20 x 0.95 | 1988 (994) | 4 | - | box x1 | ok |
| `canopy_column_cladding` | Canopy column cladding with pump number sign and emergency stop | 0.60 x 0.67 x 5.20 | 3458 (1728) | 13 | - | box x1 | ok |
| `canopy_column_cladding_2` | Canopy column cladding, pump number 2 | 0.60 x 0.67 x 5.20 | 3458 (1728) | 13 | - | box x1 | ok |
| `canopy_downlight` | Canopy LED downlight, surface mounted | 0.62 x 0.62 x 0.10 | 2456 (1228) | 7 | - | none x0 | ok |
| `price_totem` | Price pylon with logo head, three fuel price panels and service panel | 1.76 x 0.50 x 7.00 | 3752 (1876) | 11 | - | box x1 | ok |
| `forecourt_bin_unit` | Forecourt service unit: hooded bin, paper-towel dispenser, squeegee bucket | 0.99 x 0.44 x 1.52 | 3900 (1950) | 15 | squeegee - squeegee lifts out of the bucket (part squeegee, slides 0.35 m up); bin = TrashBin target | compound x3 | ok |
| `air_water_post` | Air and water service post: tyre inflator with gauge and hose, water tap | 0.57 x 0.35 x 1.66 | 5040 (1814) | 18 | - - use: tyre inflator (examine / small task) | box x1 | ok |
| `vacuum_post` | Coin-operated car vacuum cleaner with boom and hose | 0.64 x 0.64 x 1.93 | 4458 (2228) | 11 | - - examine; coin slot | box x1 | ok |
| `ashtray_bin` | Outdoor ashtray pillar with stub plate | 0.32 x 0.32 x 1.00 | 2794 (1396) | 8 | - | box x1 | ok |
| `bench_outdoor` | Outdoor bench, hardwood slats on cast-iron frames | 1.60 x 0.61 x 0.81 | 3564 (1782) | 3 | - | compound x2 | ok |
| `display_rack_outdoor` | Outdoor sales rack: firewood bundles, charcoal, kindling | 1.32 x 0.51 x 1.72 | 8372 (3012) | 8 | - | box x1 | ok |
| `gas_bottle_cage` | Propane exchange cage with cylinders, lockable door and warning signs | 1.34 x 0.76 x 1.85 | 13498 (4858) | 12 | door - left door opens (part door, hinge on the left post, 110 deg); padlocked - key at the till | box x2 | ok |
| `ice_chest` | Outdoor ice-bag freezer chest with hinged lid | 1.26 x 0.77 x 0.97 | 5458 (1962) | 11 | lid - lid opens upwards (part lid, hinge at the rear top edge, 70 deg); ice bags inside | box x2 | ok |
| `screenwash_pallet` | Pallet display of screen-wash canisters with offer sign | 1.21 x 0.80 x 1.52 | 6360 (2288) | 8 | - | box x1 | ok |
| `parking_sign` | Customer parking sign on a post | 0.50 x 0.09 x 2.46 | 2608 (1304) | 6 | - | box x1 | ok |
| `sign_schritttempo` | Walking-pace sign for the station area | 0.60 x 0.09 x 2.36 | 1550 (0) | 5 | - | box x1 | ok |
| `sign_warning_set` | Pump safety sign: engine off, no smoking, no phone | 0.42 x 0.02 x 0.90 | 1566 (0) | 5 | - | none x0 | ok |
| `traffic_cone` | Traffic cone with reflective sleeve | 0.28 x 0.28 x 0.50 | 1148 (0) | 3 | - | box x1 | ok |
| `drain_channel` | Linear drain channel with cast-iron slotted grate, 1 m piece | 1.00 x 0.16 x 0.03 | 1592 (0) | 4 | - | none x0 | ok |
| `manhole_cover` | Round cast-iron manhole cover with frame | 0.72 x 0.72 x 0.03 | 4064 (2032) | 3 | - | none x0 | ok |
| `kerb_stone` | Granite kerb stone, 1 m piece on a concrete haunch | 1.00 x 0.22 x 0.25 | 516 (0) | 3 | - | box x1 | ok |
| `wheel_stop` | Rubber parking wheel stop with reflective inlays | 1.80 x 0.15 x 0.10 | 2140 (1070) | 4 | - | box x1 | ok |
| `bicycle_stand` | Bicycle stand: three hoops on ground rails, forgotten cable lock | 1.50 x 0.80 x 0.84 | 3332 (1666) | 4 | - | compound x3 | ok |
| `planter_box` | Concrete planter trough with a boxwood shrub | 1.02 x 0.48 x 0.98 | 3852 (1926) | 8 | - | box x1 | ok |
| `wall_light_exterior` | Exterior bulkhead wall light with guard | 0.30 x 0.12 x 0.16 | 2492 (1246) | 4 | - | none x0 | ok |
| `sliding_door_set` | Automatic sliding shop entrance: frame, operator box, two glass leaves, sensors | 2.20 x 0.31 x 2.60 | 3452 (1724) | 12 | leaf_left, leaf_right - leaf_left slides 0.95 m to -X, leaf_right 0.95 m to +X (clear opening 1.9 x 2.2 m); AutoDoor.leftPanel / rightPanel = the two parts | compound x5 | ok |
| `night_pay_hatch` | Night-pay window with speaker grille and cash drawer | 0.90 x 0.32 x 1.13 | 2604 (1302) | 12 | drawer - drawer slides 0.22 m towards the customer (part drawer) | box x2 | ok |
| `wheelie_bin` | 1100 litre four-wheel waste container with hinged lid | 1.42 x 1.16 x 1.33 | 6374 (2294) | 9 | lid - lid opens backwards (part lid, hinge on the rear rim, 75 deg); TrashContainer.lid = part lid | box x2 | ok |
| `roller_shutter` | Exterior roller shutter: box, guide rails, slatted curtain | 1.96 x 0.22 x 1.62 | 3240 (1620) | 6 | curtain - curtain slides up 1.22 m into the box (part curtain); RollerShutter.panel = part curtain (move instead of scale) | none x0 | ok |
| `postbox_wall` | Wall letter box of the village post (invented, no real logo) | 0.46 x 0.23 x 0.66 | 2106 (1052) | 7 | - | box x1 | ok |
| `defibrillator_box` | Defibrillator wall cabinet with clear door and alarm lamp | 0.40 x 0.22 x 0.51 | 1800 (0) | 8 | door - door opens (part door, hinge on the left, 110 deg) | box x2 | ok |
| `back_door_steel` | Steel delivery / emergency exit door with frame, panic bar inside | 1.12 x 0.22 x 2.16 | 2306 (1152) | 11 | leaf - leaf opens outwards (part leaf, hinge on the left seen from outside, -100 deg); Door.openAngle | compound x4 | ok |
| `cctv_camera` | CCTV bullet camera on a wall bracket | 0.11 x 0.31 x 0.22 | 2416 (1208) | 7 | - | none x0 | ok |
| `intercom_post` | Forecourt help-point intercom post | 0.26 x 0.20 x 1.39 | 1638 (0) | 8 | - - call button (rings the till) | box x1 | ok |
| `carwash_sign` | Illuminated car-wash programme sign on two posts | 0.96 x 0.16 x 2.22 | 2600 (1300) | 8 | - | box x1 | ok |
| `newspaper_box` | Self-service newspaper box on a post, coin slot, flip-up lid | 0.44 x 0.39 x 1.39 | 1658 (0) | 10 | lid - lid tilts up 70 deg about its back hinge (part lid); coin slot examine | box x2 | ok |
| `lamp_post_forecourt` | Car-park LED street light, 6 m tapered mast with arm | 0.32 x 1.56 x 6.10 | 4302 (2150) | 7 | - | box x1 | ok |
| `oil_spill_kit` | Oil spill kit: yellow absorbent bin with hinged lid, shovel and hand brush | 0.73 x 0.53 x 0.80 | 2854 (1426) | 6 | lid, shovel - lid opens 100 deg about its back hinge (part lid); shovel can be taken (part shovel) | box x3 | ok |
| `gully_grate` | Square street gully with cast-iron grate, leaves and grit | 0.50 x 0.50 x 0.03 | 1216 (0) | 5 | - | none x0 | ok |

## GasStation/Beverages  (42)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `prod_cola_can` | Kola Nox cola, 33 cl can | 0.07 x 0.07 x 0.12 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cola_pet` | Kola Nox cola, 50 cl bottle | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cola_pet15` | Kola Nox cola, 1.5 l bottle | 0.09 x 0.09 x 0.34 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cola_zero_can` | cola_zero_can | 0.07 x 0.07 x 0.12 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cola_zero_pet` | cola_zero_pet | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_soda_orange_pet` | Zischti orange soda, 50 cl | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_soda_orange_can` | soda_orange_can | 0.07 x 0.07 x 0.12 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_soda_lemon_pet` | soda_lemon_pet | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_soda_lemon_can` | soda_lemon_can | 0.07 x 0.07 x 0.12 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_water_still_pet` | Gletscherli still water, 50 cl | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_water_still_pet15` | Gletscherli still water, 1.5 l | 0.09 x 0.09 x 0.34 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_water_sparkling_pet` | water_sparkling_pet | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_water_sparkling_pet15` | water_sparkling_pet15 | 0.09 x 0.09 x 0.34 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icetea_pet` | Seebrise peach iced tea, 50 cl | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icetea_pet15` | icetea_pet15 | 0.09 x 0.09 x 0.34 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icetea_lemon_pet` | icetea_lemon_pet | 0.06 x 0.06 x 0.22 | 1982 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_energy_can` | Nachtfalter energy drink, 25 cl can | 0.05 x 0.05 x 0.13 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_energy_blue_can` | energy_blue_can | 0.05 x 0.05 x 0.13 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icecoffee_can` | Kafi Chalt iced coffee, 25 cl can | 0.05 x 0.05 x 0.13 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_beer_bottle` | Hopfenhans lager, 33 cl bottle | 0.06 x 0.06 x 0.24 | 1172 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_beer_can` | Hopfenhans lager, 50 cl can | 0.07 x 0.07 x 0.17 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_beer_dark_can` | beer_dark_can | 0.07 x 0.07 x 0.17 | 808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_beer_dark_bottle` | beer_dark_bottle | 0.06 x 0.06 x 0.24 | 1172 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_wine_red` | Rebhang Merlot, 75 cl | 0.08 x 0.08 x 0.31 | 1420 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_wine_white` | wine_white | 0.08 x 0.08 x 0.31 | 1420 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_spirit_herb` | Alpengeist herbal spirit, 70 cl | 0.08 x 0.08 x 0.27 | 1298 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_spirit_kirsch` | spirit_kirsch | 0.08 x 0.08 x 0.27 | 1298 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_smoothie_berry` | Fruchtwerk berry smoothie | 0.06 x 0.06 x 0.15 | 1338 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_smoothie_mango` | smoothie_mango | 0.06 x 0.06 x 0.15 | 1338 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_milk_carton` | Muuh! whole milk, 1 l carton | 0.07 x 0.07 x 0.23 | 342 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_juice_carton` | Sunnehang orange juice, 1 l carton | 0.07 x 0.07 x 0.23 | 342 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_juice_apple_carton` | juice_apple_carton | 0.07 x 0.07 x 0.23 | 342 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_choco_milk_brick` | SchoggiMuuh chocolate milk brick | 0.06 x 0.04 x 0.11 | 200 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_energy_shot` | Nachtfalter energy shot, 60 ml | 0.04 x 0.04 x 0.10 | 774 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icecoffee_cup` | Kafi Chalt cappuccino, chilled cup with dome lid and straw | 0.09 x 0.09 x 0.17 | 472 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_sports_drink` | Isofit sports drink, 50 cl sport-cap bottle | 0.07 x 0.07 x 0.24 | 1374 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_sports_drink_orange` | sports_drink_orange | 0.07 x 0.07 x 0.24 | 1374 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cola_sixpack` | Kola Nox cola, six-pack of cans in shrink film | 0.21 x 0.14 x 0.12 | 2228 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_beer_sixpack` | beer_sixpack | 0.21 x 0.14 x 0.12 | 2228 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_beer_crate` | Hopfenhans crate (Harass) with 20 bottles | 0.40 x 0.30 x 0.26 | 6808 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_wine_bagbox` | Rebhang Dôle red wine, 3 l bag-in-box | 0.19 x 0.12 x 0.23 | 316 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_wine_box` | Rebhang Dôle red wine, 3 l bag-in-box | 0.19 x 0.12 x 0.23 | 316 (0) | 1 | - - pick up / scan / restock | box x1 | ok |

## GasStation/Products  (105)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `prod_chips_paprika` | Chnusperli paprika crisps, 175 g | 0.19 x 0.08 x 0.27 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_chips_nature` | chips_nature | 0.19 x 0.08 x 0.27 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_peanut_flips` | Bergflips peanut puffs, 200 g | 0.19 x 0.08 x 0.27 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_peanuts_bag` | Nüsslihans salted peanuts, 150 g | 0.13 x 0.06 x 0.18 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_gummy_bears` | Brummbären fruit gums, 200 g | 0.12 x 0.04 x 0.19 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_sour_sweets` | sour_sweets | 0.12 x 0.04 x 0.19 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_chocolate_bar` | Gipfelglück milk chocolate, 100 g | 0.16 x 0.08 x 0.01 | 196 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_chocolate_bar_dark` | chocolate_bar_dark | 0.16 x 0.08 x 0.01 | 196 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_candy_bar` | Riegu caramel bar, 50 g | 0.11 x 0.03 x 0.02 | 196 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_candy_bar_nut` | candy_bar_nut | 0.11 x 0.03 x 0.02 | 196 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_gum_pack` | Frischluft mint chewing gum | 0.08 x 0.03 x 0.11 | 80 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_biscuits_box` | Guetzli butter biscuits, 125 g | 0.16 x 0.05 x 0.07 | 80 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cereal_box` | Morgerot crunchy muesli, 500 g | 0.19 x 0.07 x 0.28 | 80 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_tea_box` | Alpkraft herbal tea, 20 bags | 0.13 x 0.07 x 0.08 | 80 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_noodle_cup` | Nudle Blitz instant noodles | 0.10 x 0.11 x 0.11 | 492 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_noodle_cup_hot` | noodle_cup_hot | 0.10 x 0.11 x 0.11 | 492 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_ravioli_tin` | Dosechuchi ravioli, 400 g tin | 0.08 x 0.08 x 0.11 | 720 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_soup_tin` | soup_tin | 0.08 x 0.08 x 0.11 | 720 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_tuna_tin` | Seefang tuna, 160 g tin | 0.09 x 0.09 x 0.04 | 720 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_jam_jar` | Grosi's apricot jam | 0.07 x 0.07 x 0.12 | 1046 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_instant_coffee_jar` | Wachmacher instant coffee | 0.06 x 0.06 x 0.15 | 1046 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_coffee_beans_bag` | Röstwerk coffee beans, 500 g | 0.11 x 0.08 x 0.24 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_sandwich_ham` | Znüni ham & egg sandwich | 0.17 x 0.07 x 0.07 | 824 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_sandwich_cheese` | sandwich_cheese | 0.17 x 0.07 x 0.07 | 824 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_frozen_pizza` | Ofefrisch frozen pizza | 0.27 x 0.04 x 0.27 | 80 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_pasta_bag` | Hörnli pasta, 500 g | 0.13 x 0.06 x 0.18 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_yoghurt_cup` | Muuh! strawberry yoghurt | 0.08 x 0.08 x 0.08 | 452 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_smokes_red` | Cigarette pack (fictional brand) | 0.06 x 0.02 x 0.09 | 92 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_smokes_blue` | Cigarette pack (fictional brand) | 0.06 x 0.02 x 0.09 | 92 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_smokes_gold` | Cigarette pack (fictional brand) | 0.06 x 0.02 x 0.09 | 92 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_motor_oil` | Vollgas 5W-30 motor oil, 1 l bottle | 0.12 x 0.06 x 0.24 | 946 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_motor_oil_10w40` | motor_oil_10w40 | 0.12 x 0.06 x 0.24 | 946 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_screenwash_5l` | Klarblick screen wash -20 °C, 5 l canister | 0.19 x 0.12 x 0.30 | 1698 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_screenwash_summer_5l` | screenwash_summer_5l | 0.19 x 0.12 x 0.30 | 1698 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_exhaust_fluid_10l` | Noxab diesel exhaust fluid, 10 l canister | 0.23 x 0.21 x 0.32 | 2086 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_deicer_spray` | Frostfrei windscreen de-icer spray, 400 ml | 0.07 x 0.07 x 0.22 | 756 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_air_freshener` | Duftberg hanging car air freshener | 0.08 x 0.00 x 0.12 | 496 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_air_freshener_vanilla` | air_freshener_vanilla | 0.08 x 0.00 x 0.12 | 496 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_air_freshener_ocean` | air_freshener_ocean | 0.08 x 0.00 x 0.12 | 496 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_lighter` | Flämmli pocket lighter | 0.02 x 0.01 x 0.08 | 312 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_lighter_blue` | lighter_blue | 0.02 x 0.01 x 0.08 | 312 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_lighter_green` | lighter_green | 0.02 x 0.01 x 0.08 | 312 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_lighter_yellow` | lighter_yellow | 0.02 x 0.01 x 0.08 | 312 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_lighter_black` | lighter_black | 0.02 x 0.01 x 0.08 | 312 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_lighter_display` | Counter display tray with 16 Flämmli lighters | 0.22 x 0.15 x 0.12 | 5160 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_batteries_aa` | Voltan AA batteries, blister of four | 0.09 x 0.02 x 0.12 | 768 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_phone_cable` | Stromli USB-C charging cable, blister card | 0.09 x 0.02 x 0.17 | 1276 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_toll_sticker` | Passmarke annual road sticker (invented), in film sleeve | 0.10 x 0.00 x 0.14 | 200 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_road_map` | Wegweiser folded road map of central Switzerland | 0.11 x 0.02 x 0.20 | 396 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_newspaper_rigibote` | Rigi-Bote local newspaper, folded | 0.32 x 0.24 x 0.02 | 236 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_newspaper_tagespost` | newspaper_tagespost | 0.32 x 0.24 x 0.02 | 236 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_newspaper_blitz` | newspaper_blitz | 0.32 x 0.24 x 0.02 | 236 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_magazine_auto` | Auto & Alp car magazine | 0.21 x 0.01 x 0.29 | 356 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_magazine_landfrau` | magazine_landfrau | 0.21 x 0.01 x 0.29 | 356 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_magazine_raetsel` | magazine_raetsel | 0.21 x 0.01 x 0.29 | 356 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_magazine_tv` | magazine_tv | 0.21 x 0.01 x 0.29 | 356 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_scratch_cards` | Glücksrappen scratch cards, counter pad | 0.11 x 0.16 x 0.01 | 104 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_mints_tin` | Bise peppermints, pocket tin | 0.06 x 0.10 x 0.02 | 668 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_gum_display` | Counter display box of Frischluft chewing gum | 0.17 x 0.12 x 0.12 | 1412 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_tissues_pocket` | Nastüechli pocket tissues | 0.11 x 0.05 x 0.03 | 256 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_toilet_paper_4` | Wulche toilet paper, pack of four rolls | 0.21 x 0.11 x 0.21 | 1660 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_kitchen_roll_2` | Wüsch & Weg kitchen roll, pack of two | 0.23 x 0.11 x 0.23 | 924 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_dish_soap` | Glanzli washing-up liquid, 500 ml | 0.08 x 0.05 x 0.25 | 800 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cat_food_pouch` | Miauz cat food pouch, 85 g | 0.09 x 0.03 x 0.14 | 430 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_dog_treats` | Waudi dog chew sticks, 200 g zip pouch | 0.15 x 0.06 x 0.22 | 518 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icecream_tub` | Schlecki vanilla ice cream, 500 ml tub | 0.12 x 0.12 x 0.09 | 484 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icecream_tub_choco` | icecream_tub_choco | 0.12 x 0.12 x 0.09 | 484 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icecream_tub_strawberry` | icecream_tub_strawberry | 0.12 x 0.12 x 0.09 | 484 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_icecream_cone` | Schlecki Cornet ice-cream cone in wrapper | 0.17 x 0.06 x 0.06 | 252 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_ice_lolly` | Rakete orange ice lolly in flow wrap | 0.17 x 0.05 x 0.02 | 196 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_frozen_fries` | Ofefrisch frozen oven fries, 750 g bag | 0.22 x 0.07 x 0.30 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_bread_loaf` | Rigi-Beck loaf of bread in a paper bag | 0.30 x 0.13 x 0.11 | 388 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_gipfeli` | Gipfeli (butter croissant), unwrapped | 0.16 x 0.08 x 0.05 | 296 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_buerli` | Bürli (rustic bread roll), unwrapped | 0.10 x 0.10 x 0.06 | 476 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_pretzel` | Laugenbrezel (lye pretzel) with coarse salt, unwrapped | 0.14 x 0.09 x 0.03 | 1264 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_apple` | Apple (single fruit) | 0.08 x 0.08 x 0.07 | 446 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_apple_green` | apple_green | 0.08 x 0.08 x 0.07 | 446 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_banana` | Banana (single fruit) with a sticker | 0.20 x 0.06 x 0.04 | 252 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_eggs_6` | Hofglück free-range eggs, carton of six | 0.16 x 0.11 x 0.07 | 1584 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cheese_wedge` | Rigi Bergkäse cheese wedge, 200 g | 0.13 x 0.07 x 0.04 | 508 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_salami_sliced` | Bergmetzg sliced salami, 100 g pack | 0.13 x 0.02 x 0.19 | 992 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_ham_sliced` | ham_sliced | 0.13 x 0.02 x 0.19 | 992 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_butter_block` | Alpgold butter, 250 g block | 0.10 x 0.08 x 0.04 | 140 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_sugar_bag` | Chrischtall sugar, 1 kg paper bag | 0.09 x 0.07 x 0.17 | 164 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_flour_bag` | Müllerli white flour, 1 kg paper bag | 0.09 x 0.07 x 0.17 | 164 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_rice_bag` | Körnli long-grain rice, 1 kg paper bag | 0.09 x 0.07 x 0.17 | 164 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_spaghetti` | Hörnli spaghetti, 500 g | 0.07 x 0.03 x 0.28 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_ketchup` | Tomatli ketchup, squeeze bottle | 0.07 x 0.05 x 0.20 | 688 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_mustard_tube` | Senfli mild mustard, 200 g tube | 0.05 x 0.03 x 0.17 | 734 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_mayonnaise_tube` | mayonnaise_tube | 0.05 x 0.03 x 0.17 | 734 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_soup_sachet` | Suppehans alphabet soup, instant sachet | 0.11 x 0.02 x 0.14 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cough_drops` | Alpkraft herbal cough drops, 125 g bag | 0.12 x 0.04 x 0.19 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_protein_bar` | Kraftwerk chocolate protein bar, 55 g | 0.15 x 0.04 x 0.02 | 196 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cat_food_tin` | Miauz cat food pâté, 200 g ring-pull tin | 0.08 x 0.08 x 0.05 | 900 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_salami_pack` | Bergmetzg sliced salami, 100 g pack | 0.13 x 0.02 x 0.19 | 992 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_instant_soup_sachet` | Suppehans alphabet soup, instant sachet | 0.11 x 0.02 x 0.14 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_cough_drops_bag` | Alpkraft herbal cough drops, 125 g bag | 0.12 x 0.04 x 0.19 | 1152 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_screenwash_can` | Klarblick screen wash -20 °C, 5 l canister | 0.19 x 0.12 x 0.30 | 1698 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_adblue_can` | Noxab diesel exhaust fluid, 10 l canister | 0.23 x 0.21 x 0.32 | 2086 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_batteries_blister` | Voltan AA batteries, blister of four | 0.09 x 0.02 x 0.12 | 768 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_phone_cable_blister` | Stromli USB-C charging cable, blister card | 0.09 x 0.02 x 0.17 | 1276 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_toilet_paper_pack` | Wulche toilet paper, pack of four rolls | 0.21 x 0.11 x 0.21 | 1660 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_kitchen_roll` | Wüsch & Weg kitchen roll, pack of two | 0.23 x 0.11 x 0.23 | 924 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_tissues_pack` | Nastüechli pocket tissues | 0.11 x 0.05 x 0.03 | 256 (0) | 1 | - - pick up / scan / restock | box x1 | ok |
| `prod_ketchup_bottle` | Tomatli ketchup, squeeze bottle | 0.07 x 0.05 x 0.20 | 688 (0) | 1 | - - pick up / scan / restock | box x1 | ok |

## GasStation/Shop  (25)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `shopping_basket` | Shopping basket, plastic lattice with two folding wire handles | 0.44 x 0.30 x 0.37 | 1068 (0) | 3 | handle_a, handle_b - carryable; handles fold down (parts handle_a / handle_b turn about X, 86 deg to the front / rear) | box x3 | ok |
| `basket_stack_stand` | Stack of shopping baskets on a wheeled stand with sign | 0.45 x 0.35 x 0.99 | 8490 (3056) | 9 | - - take a basket | box x1 | ok |
| `floor_mat_entrance` | Entrance floor mat, ribbed rubber and aluminium with logo plate | 1.80 x 1.00 x 0.02 | 1774 (0) | 4 | - | none x0 | ok |
| `wet_floor_sign` | Wet-floor A-sign, yellow folding plastic (Achtung Rutschgefahr) | 0.31 x 0.30 x 0.64 | 2260 (1130) | 4 | - - carryable: put it next to a spill | box x1 | ok |
| `waste_bin_swing` | Shop waste bin with swing flap, brushed steel | 0.35 x 0.35 x 0.77 | 934 (0) | 5 | flap - flap swings inwards (part flap, hinge along X at its top edge, 55 deg) | box x2 | ok |
| `fire_extinguisher_wall` | Fire extinguisher 6 kg on a wall bracket with location sign | 0.21 x 0.18 x 0.90 | 2602 (1300) | 8 | - | box x1 | ok |
| `exit_sign_lit` | Illuminated emergency exit sign, ceiling mounted, double sided | 0.42 x 0.05 x 0.28 | 664 (0) | 6 | - | none x0 | ok |
| `cctv_dome` | CCTV dome camera, ceiling mounted | 0.13 x 0.13 x 0.09 | 1472 (0) | 6 | - | none x0 | ok |
| `ceiling_led_panel` | Ceiling LED light panel 0.6 x 0.6 m, surface mounted | 0.62 x 0.62 x 0.05 | 1016 (0) | 3 | - | none x0 | ok |
| `ceiling_led_panel_120` | Ceiling LED light panel 1.2 x 0.6 m, surface mounted | 1.24 x 0.62 x 0.05 | 1124 (0) | 3 | - | none x0 | ok |
| `fluorescent_batten` | Twin fluorescent batten light 1.2 m with reflector | 1.29 x 0.15 x 0.08 | 1920 (960) | 4 | - | none x0 | ok |
| `ceiling_vent_diffuser` | Ceiling ventilation diffuser 0.6 m, four-way louvres | 0.60 x 0.60 x 0.05 | 2928 (1464) | 2 | - | none x0 | ok |
| `smoke_detector` | Ceiling smoke detector with test button and LED | 0.11 x 0.11 x 0.05 | 932 (0) | 4 | - | none x0 | ok |
| `shop_wall_clock` | Round wall clock, black rim, quartz | 0.31 x 0.04 x 0.31 | 1182 (0) | 4 | hand_h, hand_m, hand_s - hands are parts (hand_h, hand_m, hand_s turn about Y through the centre, clockwise positive); modelled at 11:47 | none x0 | ok |
| `poster_promo_a` | Framed promo poster A2 in an aluminium snap frame: coffee and croissant offer | 0.46 x 0.02 x 0.63 | 602 (0) | 5 | - | none x0 | ok |
| `poster_promo_b` | Framed promo poster A2 in an aluminium snap frame: beer six-pack offer | 0.46 x 0.02 x 0.63 | 602 (0) | 5 | - | none x0 | ok |
| `poster_promo_c` | Framed promo poster A2 in an aluminium snap frame: lottery jackpot | 0.46 x 0.02 x 0.63 | 602 (0) | 5 | - | none x0 | ok |
| `sign_open_24h` | Illuminated round 24 h sign with opening-hours plate | 0.43 x 0.07 x 0.72 | 1982 (990) | 6 | - | none x0 | ok |
| `aboard_promo` | Pavement A-board, two aluminium snap frames with promo posters | 0.63 x 0.72 x 1.09 | 2304 (1152) | 6 | - | box x1 | ok |
| `sanitiser_stand` | Hand-sanitiser dispenser on a floor stand with sign and drip tray | 0.32 x 0.32 x 1.53 | 1482 (0) | 8 | - | box x1 | ok |
| `bancomat_kiosk` | Bancomat cash machine kiosk (Bergkasse): screen, keypad, card and cash slots, lit top sign | 0.56 x 0.63 x 1.80 | 3728 (1864) | 15 | - - examine / use: screen is the interaction target | box x1 | ok |
| `aircon_wall_unit` | Air-conditioning wall unit (split indoor unit) with outlet flap and pipe trunking | 0.86 x 0.20 x 0.55 | 1190 (0) | 8 | flap - outlet flap tilts (part flap, about X, 40 deg) | box x2 | ok |
| `security_mirror_convex` | Convex security mirror on a ceiling arm | 0.46 x 0.17 x 0.48 | 1400 (0) | 4 | - | none x0 | ok |
| `height_strip_door` | Height strip at the door (150 - 200 cm scale on an aluminium plate) | 0.10 x 0.00 x 0.66 | 294 (0) | 3 | - | none x0 | ok |
| `promo_floor_stand` | Cardboard promo floor display (Chnusperli crisps), three stepped trays and header board | 0.60 x 0.41 x 1.46 | 5758 (2041) | 5 | - | box x1 | ok |

## GasStation/Storage  (23)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `shelving_boltless` | Heavy-duty boltless shelving bay 1.40 m (empty) | 1.41 x 0.61 x 2.00 | 9992 (3596) | 6 | - - restock source: decks at z = 0.14, 0.74, 1.34, 1.94 (clear height 0.54 m) | compound x5 | ok |
| `shelving_boltless_stocked` | Boltless shelving bay stocked with cartons, drinks trays and canisters | 1.42 x 0.61 x 2.30 | 22036 (5508) | 14 | - | box x1 | ok |
| `box_closed` | Cardboard box, closed and taped, with supplier label (restock box) | 0.50 x 0.40 x 0.36 | 392 (0) | 4 | - - carryable restock box (Carryable 'stockbox') | box x1 | ok |
| `box_open` | Open cardboard box with crisp bags inside | 0.79 x 0.77 x 0.52 | 2200 (1086) | 5 | - | box x1 | ok |
| `boxes_flat_stack` | Stack of flattened cardboard boxes tied with string | 0.94 x 0.80 x 0.09 | 1028 (0) | 4 | - | box x1 | ok |
| `crate_plastic` | Stackable plastic crate 60 x 40 cm with handle holes | 0.60 x 0.40 x 0.32 | 3656 (1828) | 2 | - - carryable; stacks at 0.30 m pitch | box x1 | ok |
| `crate_bottles` | Drinks crate with twenty beer bottles | 0.40 x 0.30 x 0.26 | 6068 (2184) | 3 | - - carryable (deposit crates, 'Depot') | box x1 | ok |
| `pallet_euro` | Euro pallet 120 x 80 cm, used | 1.21 x 0.80 x 0.15 | 2760 (1380) | 2 | - | compound x1 | ok |
| `pallet_drinks_wrapped` | Pallet with a stretch-wrapped stack of drinks cartons and water six-packs | 1.23 x 0.83 x 1.26 | 22082 (5520) | 8 | - | box x1 | ok |
| `sack_truck` | Sack truck (hand trolley) with solid rubber wheels | 0.51 x 0.50 x 1.16 | 2864 (1432) | 5 | - - examine / push; stands upright on its toe plate | box x1 | ok |
| `step_ladder` | Folding step ladder, two steps and platform, aluminium | 0.47 x 0.65 x 0.98 | 2234 (1116) | 6 | rear - examine; rear frame folds (part rear, hinge at the top, 24 deg) | box x2 | ok |
| `roll_cage` | Roll cage (wire-mesh delivery trolley) on castors | 0.70 x 0.81 x 1.69 | 4098 (2048) | 7 | - - examine / push; cartons are loaded through the open front (-Y) | compound x4 | ok |
| `waste_container_wheeled` | Wheeled waste container 240 l with hinged lid | 0.60 x 0.77 x 1.05 | 3142 (1570) | 6 | lid - lid opens on the rear hinge (part lid, about X, -95 deg); bin bags are thrown in | box x2 | ok |
| `mop` | String mop with blue handle | 0.23 x 0.21 x 1.42 | 3612 (1806) | 5 | - - carryable (Carryable 'mop'): wipe up spills | box x1 | ok |
| `mop_bucket` | Wheeled mop bucket with wringer | 0.43 x 0.54 x 0.92 | 4352 (2176) | 10 | lever - examine / wring the mop (lever is part lever, about X, 50 deg); dirty water inside | box x2 | ok |
| `broom` | Indoor broom with wooden handle | 0.30 x 0.06 x 1.43 | 1984 (992) | 3 | - | box x1 | ok |
| `dustpan_brush` | Dustpan with hand brush | 0.23 x 0.37 x 0.07 | 1752 (0) | 4 | - | box x1 | ok |
| `cleaning_caddy` | Cleaning caddy with spray bottles, cloths and sponge | 0.42 x 0.26 x 0.31 | 2972 (1486) | 7 | - - carryable set for cleaning tasks | box x1 | ok |
| `cleaning_tool_rail` | Wall rail with clips holding squeegee, scrubbing brush, dust brush and cloth | 0.63 x 0.07 x 0.43 | 2698 (1348) | 12 | - | box x1 | ok |
| `shelf_cleaning_supplies` | Wall shelf with cleaning supplies and toilet-roll packs | 0.80 x 0.24 x 0.70 | 4970 (2484) | 7 | - | box x1 | ok |
| `canister_stack` | Stack of 5 l screen-wash canisters | 0.60 x 0.28 x 0.57 | 3078 (1538) | 4 | - | box x1 | ok |
| `ceiling_light_tube` | Fluorescent batten light with wire guard | 1.26 x 0.10 x 0.11 | 1168 (0) | 6 | - - light source: emissive tube (flicker / power cut) | none x0 | ok |
| `water_heater` | Wall-mounted electric water heater 80 l with pipes and safety valve | 0.46 x 0.52 x 1.06 | 3054 (1526) | 12 | - | box x1 | ok |

## GasStation/Bathroom  (20)

| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |
|---|---|---|---|---|---|---|---|
| `wc_toilet` | Close-coupled toilet with cistern, seat and lid | 0.44 x 0.68 x 0.80 | 4488 (2244) | 6 | flush, lid, seat - lid and seat lift (parts lid, seat: hinge about X, -95 deg); flush button on the cistern (part flush, slides 6 mm down) | box x4 | ok |
| `wc_basin` | Pedestal wash basin with mixer tap, trap and angle valves | 0.55 x 0.47 x 0.98 | 3796 (1898) | 6 | lever - tap runs (lever is part lever, about X, 25 deg) | compound x3 | ok |
| `wc_mirror` | Wall mirror in an aluminium frame with glass shelf | 0.45 x 0.12 x 0.67 | 1316 (0) | 4 | mirror - mirror face is part 'mirror' (0.41 x 0.56 m, UV 0..1) for a reflection / scare material | box x2 | ok |
| `soap_dispenser` | Wall-mounted liquid soap dispenser | 0.10 x 0.10 x 0.22 | 1298 (0) | 6 | lever - press the bar (part lever, about X, 12 deg) | box x2 | ok |
| `towel_dispenser` | Paper towel dispenser with a towel hanging out | 0.28 x 0.13 x 0.41 | 1490 (0) | 8 | towel - pull a towel (part towel slides down 0.10 m) | box x2 | ok |
| `hand_dryer` | Warm-air hand dryer with sensor | 0.26 x 0.15 x 0.28 | 2092 (1046) | 6 | - - runs when hands are near (sound + LED) | box x1 | ok |
| `wc_toilet_roll_holder` | Toilet roll holder with cover flap and roll | 0.15 x 0.12 x 0.18 | 1100 (0) | 4 | - | box x1 | ok |
| `toilet_roll_stand` | Spare toilet rolls on a chrome floor stand | 0.16 x 0.16 x 0.52 | 1696 (0) | 3 | - | box x1 | ok |
| `toilet_brush_set` | Toilet brush in its holder | 0.12 x 0.12 x 0.42 | 968 (0) | 2 | - | box x1 | ok |
| `sanitary_bin` | Slim sanitary bin with flap lid and pedal | 0.17 x 0.34 x 0.50 | 756 (0) | 4 | flap - flap opens (part flap, about X, 60 deg) | box x2 | ok |
| `wc_pedal_bin` | Round pedal bin, brushed steel, with liner | 0.26 x 0.32 x 0.37 | 1604 (0) | 3 | lid - lid opens (part lid, hinge at the back about X, 70 deg) | box x2 | ok |
| `wc_cubicle_front` | Toilet cubicle front: two pilasters, door with lock indicator, head rail | 1.00 x 0.13 x 2.03 | 3856 (1916) | 6 | door, indicator - door opens inwards on the right pilaster (part door, 95 deg); the indicator disc is part 'indicator' (turn 180 deg about Y: green / red) | compound x5 | ok |
| `sign_wc_door` | WC door sign with ladies / gents and baby-changing pictograms | 0.24 x 0.01 x 0.15 | 576 (0) | 3 | - | none x0 | ok |
| `cleaning_schedule_sleeve` | Cleaning schedule in a plastic sleeve with a pen on a string | 0.25 x 0.01 x 0.39 | 550 (0) | 8 | - - read the Reinigungsplan (Readable target; from night 3 a third set of initials appears - swap the sheet material) | none x0 | ok |
| `wc_notice_sign` | Printed notice 'please leave the WC clean' in a snap frame | 0.30 x 0.01 x 0.16 | 544 (0) | 3 | - | none x0 | ok |
| `wc_radiator_panel` | Panel radiator with thermostatic valve | 0.86 x 0.14 x 0.59 | 6564 (2362) | 5 | valve - thermostat head turns (part valve, about X) | box x2 | ok |
| `air_freshener` | Automatic air freshener unit | 0.09 x 0.07 x 0.20 | 1302 (0) | 6 | - - sprays with a hiss at intervals (sound cue) | box x1 | ok |
| `coat_hook_wall` | Double coat hook, chrome | 0.07 x 0.05 x 0.08 | 1588 (0) | 2 | - | none x0 | ok |
| `floor_drain` | Floor drain with slotted stainless grate | 0.15 x 0.15 x 0.01 | 848 (0) | 3 | - | none x0 | ok |
| `wc_ceiling_lamp` | Ceiling dome lamp with opal glass | 0.32 x 0.32 x 0.10 | 880 (0) | 4 | - - light source (emissive opal dome; flicker) | none x0 | ok |
