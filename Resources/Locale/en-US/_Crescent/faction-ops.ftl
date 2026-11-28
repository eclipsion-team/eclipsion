## operations tab

faction-ops-announcer = Operations
faction-ops-ui-military = Support from outside the sector
faction-ops-ui-corporate = Corporate operations
faction-ops-ui-header-supply = Supply { $supply }/{ $cap } | Ore { $ore }/{ $oreCap }
faction-ops-ui-underway = Underway
faction-ops-ui-none-underway = Nothing underway.
faction-ops-ui-reports = Intelligence
faction-ops-ui-no-reports = No reports yet. Infiltrate somebody to get some.
faction-ops-ui-no-reports-military = Nothing from the intelligence staff. Send agents into a sector from the Warfront tab.
faction-ops-ui-log = Log
faction-ops-ui-cost = You pay: { $cost }
faction-ops-ui-cost-credits = { $amount } cr
faction-ops-ui-cost-supply = { $amount } supply
faction-ops-ui-cost-intel = { $amount } intel on the target
faction-ops-ui-free = nothing
faction-ops-ui-time = Takes { $time }
faction-ops-ui-time-arms = Takes { $time } (the heaviest gun in the crate sets it, up to 6 minutes)
faction-ops-ui-chance = Success chance { $chance }% (lent people raise it)
faction-ops-ui-chance-now = { $chance }% chance to succeed
faction-ops-ui-target = Target
faction-ops-ui-target-intel = { $name } (intel { $intel })
faction-ops-ui-target-blocked = { $name } - { $reason }
faction-ops-ui-personnel = Ask members to send their own people
faction-ops-ui-nobody = nobody
faction-ops-ui-people = { $count } wanted
faction-ops-ui-min-level = level { $level }+
faction-ops-ui-reward = { $reward } cr each
faction-ops-ui-launch = Authorize
faction-ops-ui-launch-now = Go now
faction-ops-ui-no-command = Command access needed to authorize.
faction-ops-ui-no-funds = Not enough funds.
faction-ops-ui-cooling = Not ready again yet.
faction-ops-ui-cooldown = Ready again in { $time }
faction-ops-ui-mustering = waiting for people { $time }
faction-ops-ui-arrives = { $time }
faction-ops-ui-ordered-by = ordered by { $leader }
faction-ops-ui-lent = people { $count }/{ $slots }: { $names }
faction-ops-lent-entry = { $name } (lv { $level })
faction-ops-request-title = { $operation }: { $target }

faction-ops-target-home = Home station
faction-ops-target-independents = Independent ports

faction-ops-error-unknown = That operation is not available.
faction-ops-error-no-target = Pick a target.
faction-ops-error-round = Not while the shift is not running.
faction-ops-error-cooldown = That is not ready again yet.
faction-ops-error-intel = Not enough intel on the target.
faction-ops-error-supply = Not enough supply.
faction-ops-error-ore = Not enough ore in stock for a crate.

faction-ops-blocked-allied = allied
faction-ops-blocked-at-war = at war
faction-ops-blocked-not-at-war = not at war
faction-ops-blocked-no-front = no supply lines to hit
faction-ops-blocked-offline = nobody on shift

faction-ops-log-started = { $leader } authorized { $operation }.
faction-ops-log-mustering = { $leader } is preparing { $operation } and is asking for people.
faction-ops-log-lent = { $name } (lv { $level }) was sent to { $operation }.

faction-ops-notify-request = { $leader } is preparing { $operation } and asks for people of level { $level } or better, { $reward } cr each. Answer from your PDA.
faction-ops-notify-agent-caught = Security caught a foreign agent in our offices. The trail leads to { $faction }.
faction-ops-notify-agent-unknown = Security caught a foreign agent in our offices. Nobody knows who sent them.
faction-ops-notify-embezzled = { $amount } cr is missing from the treasury.
faction-ops-notify-works = Sabotage at { $territory }: the works are down for about { $minutes } minutes.
faction-ops-notify-defences = Sabotage at { $territory }: fire control and turrets are down for about { $minutes } minutes.
faction-ops-notify-supply = Our supply lines were hit. { $amount } supply lost and everything inbound is delayed.
faction-ops-notify-assault = Hostile drop pods are coming down on { $territory }!
faction-ops-notify-sensors = The sensor array at { $territory } picked up something moving against it. Expect trouble in about { $minutes } minutes.

faction-ops-result-called-off = { $operation } was called off. Costs were returned.
faction-ops-owed-paid = { $amount } cr from an operation you paid for were waiting for you and went to your account.
faction-ops-result-trade-good = The run to { $partner } is back with { $profit } cr profit.
faction-ops-result-trade-bad = The run to { $partner } went bad. { $lost } cr lost.
faction-ops-result-intel-good = Our agents report on { $target }. Intel on them is now { $intel }.
faction-ops-result-intel-bad = Our agents came back from { $target } with nothing.
faction-ops-result-embezzle-good = { $amount } cr moved out of the { $target } treasury.
faction-ops-result-sabotage-good = { $operation } at { $target } worked, good for about { $minutes } minutes.
faction-ops-result-sabotage-bad = { $operation } against { $target } failed.
faction-ops-result-supply-good = { $target } lost { $amount } supply and their shipments are delayed.
faction-ops-result-assault = { $count } hired guns are dropping on { $target }.
faction-ops-result-reinforce = { $count } reinforcements are dropping at { $target }.
faction-ops-result-personnel = { $count } soldiers are dropping at the home station.
faction-ops-result-arms = Arms shipment with { $count } { $count ->
    [one] gun
   *[other] guns
} is dropping at the home station.
faction-ops-result-naval = { $count } picket drones are taking station at { $target }.
faction-ops-result-funding = { $amount } cr arrived in the treasury.
faction-ops-result-ore = { $count } crates of ore are dropping at the home station.

faction-ops-report = { $faction }: treasury { $treasury } cr, { $members } on shift, supply { $supply }, { $operations } operations underway. Holds: { $territories }.
faction-ops-report-territory = { $name } (L{ $level })
faction-ops-report-none = nothing

faction-ops-trade-run = Trade run
faction-ops-trade-run-desc = Send a freighter with goods to another faction or the independent ports. Usually comes back with a profit. A partner faction takes a small tariff.
faction-ops-trade-convoy = Trade convoy
faction-ops-trade-convoy-desc = A whole convoy. More money in, more out, more to lose.
faction-ops-intel = Infiltration
faction-ops-intel-desc = Agents get inside another faction and report back: treasury, numbers, holdings. Every success adds intel on them, which the dirtier work uses up. Nothing is known about anybody without it.
faction-ops-embezzle = Embezzlement
faction-ops-embezzle-desc = Somebody on the inside moves a tenth of their treasury into ours, 40000 cr at most.
faction-ops-sabotage-works = Sabotage production
faction-ops-sabotage-works-desc = Shut down the works on one of their territories for a while.
faction-ops-sabotage-defences = Sabotage defences
faction-ops-sabotage-defences-desc = Knock out fire control and turrets on one of their territories for a few minutes.
faction-ops-sabotage-supply = Raid supply lines
faction-ops-sabotage-supply-desc = Hit a military faction's supply from outside the sector and delay what they have inbound.
faction-ops-assault = Hired assault
faction-ops-assault-desc = Pay for a drop on an enemy territory. Only against a faction we are at war with.
faction-ops-reinforce = Reinforcements
faction-ops-reinforce-desc = Three soldiers to hold the home station or a territory, on top of what the garrison allows. Like all support it takes longer the further our nearest sector is from here.
faction-ops-personnel = Personnel
faction-ops-personnel-desc = Two soldiers sent to the home station. They fall in behind whoever asked if that one has room in the squad, otherwise they wait to be picked up.
faction-ops-arms = Arms shipment
faction-ops-arms-desc = Order up to three guns from outside the sector, each with two spare magazines. The guns are paid in credits on top of the supply, and the heavy ones cost a fortune.
faction-ops-naval = Naval support
faction-ops-naval-desc = Extra picket drones over one of our territories.
faction-ops-funding = Funding
faction-ops-funding-desc = Ask home for money instead of men or guns. War supply is traded for credits in the treasury.
faction-ops-ore = Ore shipment
faction-ops-ore-desc = Have ore from the mining sectors we hold brought in. One crate for every 30 ore in stock, two at most.
faction-ops-offensive = Offensive

territory-console-defence-sabotaged = Still down from the sabotage.

## warfront tab

warfront-ui-heading = Outer sectors
warfront-ui-turn = Next movements in { $time }
warfront-ui-supply = Supply { $supply }/{ $cap } | Ore { $ore }/{ $oreCap }
warfront-ui-income = Each turn: { $credits } cr, { $ore } ore, { $supply } supply. The credits only come in while somebody is on shift.
warfront-ui-score-entry = { $faction }: { $sectors } sectors, { $wins } campaigns won
warfront-ui-locked = This is where you are. The war goes around it.
warfront-ui-held = Held by { $owner }.
warfront-ui-held-capital = Held by { $owner }. Capital.
warfront-ui-yield = Pays { $credits } cr and { $ore } ore each turn, supply value { $supply }
warfront-ui-defence = Defence { $defence }%, hold { $hold }/{ $max }
warfront-ui-region-split = { $region }: whoever holds all of it gets { $credits } cr and { $supply } supply more each turn.
warfront-ui-region-held = { $region }: all held by { $owner }, { $credits } cr and { $supply } supply more each turn.
warfront-ui-map-hint = Scroll to zoom, drag to move, right click to reset
warfront-kind-plain = Open sector
warfront-kind-bank = Banking hub: pays more than anything else out here, and traders and agents earn the most
warfront-kind-barracks = Barracks: more supply, infantry is raised here and costs a fifth less while we hold one
warfront-kind-institute = Institute: schools, archives and laboratories. Everybody working here learns faster
warfront-kind-logistics = Logistics hub: while we hold one, support from outside and armies on the march get here a quarter quicker
warfront-kind-fortress = Fortress: hard to take, hard to work in, pays well for those who manage
warfront-kind-mine = Mining belt: ore for whoever holds it
warfront-kind-trade = Trade hub: pays well, and traders working here earn more
warfront-kind-shipyard = Shipyard: frigate squadrons are raised here
warfront-kind-tag-fortress = fort
warfront-kind-tag-mine = mine
warfront-kind-tag-trade = trade
warfront-kind-tag-shipyard = yard
warfront-kind-tag-bank = bank
warfront-kind-tag-barracks = barracks
warfront-kind-tag-plain = open
warfront-kind-tag-institute = institute
warfront-kind-tag-logistics = depot
warfront-ui-unit = { $name } - { $strength }%{ $veterancy ->
    [0] { "" }
   *[other] , veteran { $veterancy }
}
warfront-ui-unit-detail = { $soldiers } soldiers{ $ships ->
    [0] { "" }
   *[other] , { $ships } ships
} - { $equipment }
warfront-ui-total = { $units } units, { $soldiers } soldiers, { $ships } ships
warfront-ui-empty = Nobody here.
warfront-ui-pending = An offensive is already forming up against this sector.
warfront-ui-out-of-reach = None of our armies border this sector.
warfront-ui-from = Attack from
warfront-ui-from-option = { $sector } ({ $units } units)
warfront-ui-attack = Order offensive ({ $supply } supply)
warfront-ui-attack-note = Everything in the sector but its weakest unit marches, the further the longer. Every won battle wears one hold off the sector, it only falls at none or once nobody is left to defend it, and it digs back in by one every turn it is left alone. Taking a sector takes several turns of attacks in a row. Militia fight harder on their own ground. Attacking a sector nobody has looked into is a gamble. People lent by members make the army fight better.
warfront-ui-raise-heading = Raise a unit (ships need a shipyard, a barracks makes infantry cheaper, a sector holds four units)
warfront-ui-raise-option = { $unit } - { $supply } supply
warfront-ui-raise = Raise
warfront-ui-battles = Battles
warfront-ui-no-battles = No battles yet.
warfront-ui-battle-row = Turn { $turn }: { $attacker } attacked { $sector }
    { $outcome }
warfront-ui-battle-summary = { $attacker } attacked { $sector } from { $from }, held by { $defender }. { $minutes } min ago.
warfront-ui-battle-result = { $outcome } for the attacker. Strength { $attack } against { $defence }.
warfront-ui-battle-commanders = { $count } lent commanders with the attack.
warfront-ui-battle-captured = The sector was taken.
warfront-ui-battle-hold = The sector holds, { $hold } left.
warfront-ui-battle-attackers = Attackers:
warfront-ui-battle-defenders = Defenders:
warfront-ui-battle-nobody = - nobody
warfront-ui-battle-force = - { $name }: { $before } > { $after } soldiers{ $ships ->
    [0] { "" }
   *[other] , { $ships } > { $shipsAfter } ships
} ({ $equipment })

warfront-militia = local militia
warfront-unit-name = { $unit } No. { $number }
warfront-raised = { $unit } raised at { $sector }.
warfront-log-battle = Outer sectors: { $attacker } attacked { $defender } at { $sector }. { $outcome } for the attacker.
warfront-result-offensive = Offensive on { $sector }: { $outcome }.
warfront-campaign-won = { $faction } has won the war for the outer sectors and takes { $prize } cr. The front is redrawn.

warfront-outcome-decisivevictory = Decisive victory
warfront-outcome-closevictory = Close victory
warfront-outcome-closedefeat = Close defeat
warfront-outcome-decisivedefeat = Decisive defeat

warfront-error-unknown = No such sector.
warfront-error-not-ours = We do not hold that sector.
warfront-error-bad-target = That sector cannot be attacked.
warfront-error-not-linked = Those sectors do not border each other.
warfront-error-no-units = No units there to send.
warfront-error-no-supply = Not enough supply.
warfront-error-no-shipyard = We hold no shipyard to build ships in.
warfront-error-already-ordered = That army already has its orders.

warfront-unit-militia = Militia
warfront-unit-line = Line Infantry
warfront-unit-grenadiers = Grenadiers
warfront-unit-armour = Armoured Battalion
warfront-unit-frigates = Frigate Squadron
warfront-equipment-militia = old rifles, whatever they could find
warfront-equipment-line = rifles, light machine guns
warfront-equipment-grenadiers = hardsuits, shotguns, breaching charges
warfront-equipment-armour = armoured vehicles, heavy guns
warfront-equipment-frigates = frigates, boarding parties



## retinue pda program

retinue-program-name = Retinue
retinue-ui-unavailable = Your faction keeps no retinues.
retinue-ui-kind-house = Noble house
retinue-ui-kind-party = Party cell
retinue-ui-kind-network = Network
retinue-ui-kind-network-tap = Family
retinue-ui-kind-network-srm = Hunt cell
retinue-ui-kind-network-cmm = Watch
retinue-ui-title = { $kind } { $name }
retinue-ui-name-placeholder = name
retinue-ui-rename = Rename
retinue-ui-coffers = Coffers: { $amount } cr
retinue-ui-collect = Collect
retinue-ui-roster-house = Retainers { $count }/{ $max }
retinue-ui-roster-party = Party members { $count }/{ $max }
retinue-ui-roster-network = Agents { $count }/{ $max }
retinue-ui-roster-network-tap = Kin { $count }/{ $max }
retinue-ui-roster-network-srm = Hunters { $count }/{ $max }
retinue-ui-roster-network-cmm = Volunteers { $count }/{ $max }
retinue-ui-npc = { $name }, { $role }, lv { $level }
retinue-ui-npc-stats = { $xp }/{ $next } xp | weapon { $weapon } armor { $armor } kit { $kit }
retinue-ui-npc-stats-max = max level | weapon { $weapon } armor { $armor } kit { $kit }
retinue-ui-ready = Ready
retinue-ui-on-mission = On mission: { $mission }
retinue-ui-back-in = back in { $time }
retinue-ui-recovering = Recovering, { $time }
retinue-ui-lent = Lent to the faction
retinue-ui-deployed = With you in the sector
retinue-ui-recall = Send home
retinue-ui-summon = Call in
retinue-ui-dismiss = Dismiss
retinue-ui-send = Send
retinue-ui-upgrade = { $what } { $price }
retinue-ui-upgrade-max = { $what } max
retinue-ui-upgrade-weapon = Weapon
retinue-ui-upgrade-armor = Armor
retinue-ui-upgrade-kit = Kit
retinue-ui-recruit = Recruit
retinue-ui-role-option = { $role } - { $price } cr
retinue-ui-requests = Faction requests
retinue-ui-no-requests = The leadership is not asking for anybody.
retinue-ui-duties = Field duties
retinue-ui-duties-hint = Anybody of the faction can add to these. The pay is split by who did how much.
retinue-ui-duty-title = { $duty } ({ $progress }/{ $goal })
retinue-ui-duty-reward = { $reward } cr to split{ $supply ->
    [0] {""}
   *[other] , { $supply } supply
}{ $treasury ->
    [0] {""}
   *[other] , { $treasury } cr to the treasury
}. Your part so far: { $mine }
retinue-ui-duty-leaves = Replaced in { $time }
faction-duty-hunt = Clear out hostiles
faction-duty-purge = Purge the sector of hostiles
faction-duty-capture = Take a territory
faction-duty-repel = Beat off a raid on our ground
faction-duty-operations = See operations through
faction-duty-trade = Sell trade goods
faction-duty-depot = Serve outsiders at our supply depots
faction-duty-roundend-header = [color=lightskyblue]Field duties this shift[/color]
faction-duty-roundend-faction = { $faction }: { $count } done
faction-duty-roundend-top = { $name } ({ $faction }) earned { $amount } cr on duties
retinue-ui-standing = Standing { $rank }/{ $max }, merit { $merit }{ $next ->
    [0] {""}
   *[other] /{ $next }
}, { $discount }% off recruits and gear
retinue-log-standing = Your standing with the faction rose to { $rank }.
faction-duty-paid = Duty done: { $duty }. Your share, { $amount } cr, is in your account.
faction-duty-done = Duty done: { $duty }. { $paid } cr paid out to { $people } of ours, { $treasury } cr to the treasury{ $supply ->
    [0] {""}
   *[other] , { $supply } supply to the front
}.
retinue-ui-request-detail = { $leader } wants level { $level }+, pays { $reward } cr, { $slots } more wanted
retinue-ui-request-leaves = leaves in { $time }
retinue-ui-lend = Lend
retinue-ui-lend-option = { $operation } ({ $reward } cr)
retinue-ui-log = Log

retinue-companion-name = { $name } of { $house }

retinue-error-unknown = That did not work.
retinue-error-busy = Not available right now.
retinue-error-collect = Nothing to collect, or no bank account.
retinue-error-full = No room for more people. Two at most.
retinue-error-funds = Not enough money in your account.
retinue-error-level = Not experienced enough for that.
retinue-error-maxed = Already the best there is.
retinue-error-name = Not a usable name.
retinue-error-no-body = This one does not do field work.
retinue-error-deployed = Too many of your people are out already.
retinue-error-squad-full = Your squad is full, two at most counting escorts. Send somebody off first.
retinue-error-ground = Pods only come down on your faction's station or ground it holds.
retinue-error-not-deployed = Not in the sector.
retinue-error-down = Too badly hurt to be pulled out.
retinue-error-request-gone = That request is closed.
retinue-error-request-level = They asked for somebody more experienced.
retinue-error-request-unpaid = The treasury cannot pay the reward.

retinue-log-recruited = { $name } joined as { $role }.
retinue-log-mission-good = { $name } is back from { $mission }: success, { $reward } cr.
retinue-log-mission-bad = { $name } is back from { $mission }: failed.
retinue-log-mission-hurt = { $name } came back from { $mission } wounded.
retinue-log-mission-dead = { $name } did not come back from { $mission }.
retinue-log-lent-good = { $name } is back from the faction's operation, a success. { $reward } cr paid.
retinue-log-lent-bad = { $name } is back from the faction's operation, a failure. { $reward } cr paid.
retinue-log-lent-hurt = { $name } came back from the faction's operation wounded.
retinue-log-lent-dead = { $name } was killed on the faction's operation.
retinue-log-lent-called-off = { $name } is back, the faction's operation was called off. Nothing paid.
retinue-log-fallen = { $name } went down and was carried out. Out for a good while.
retinue-log-killed = { $name } was killed and is gone for good.

retinue-role-field-agent = Field agent
retinue-role-operative = Operative
retinue-role-analyst = Analyst
retinue-role-sleeper = Sleeper agent
retinue-role-commissar = Kommissar
retinue-role-agitator = Agitator

retinue-mission-drill = Drill
retinue-mission-patrol = Patrol
retinue-mission-estate = Collect dues
retinue-mission-escort = Convoy escort
retinue-mission-raid = Outpost raid
retinue-mission-frontline = Tour at the front
retinue-mission-course = Training course
retinue-mission-courier = Courier run
retinue-mission-shadow = Shadow a mark
retinue-mission-market = Work the markets
retinue-mission-infiltrate = Infiltration
retinue-mission-deepcover = Deep cover
retinue-mission-party-drill = Militia drill
retinue-mission-party-patrol = Workers' patrol
retinue-mission-party-dues = Collect party dues
retinue-mission-party-agitation = Agitation
retinue-mission-party-convoy = Guard a relief convoy
retinue-mission-party-purge = Root out saboteurs
retinue-mission-party-front = Volunteer detachment at the front

## warfront intel

faction-ops-infiltrate = Sector infiltration
warfront-ui-unknown = No intelligence on this sector. Agents have to get inside before we know what stands here.
warfront-ui-intel-turns = Report good for { $turns } more turns.
warfront-ui-defence-unknown = Defence { $defence }%, hold unknown
warfront-ui-infiltrate = Infiltrate ({ $supply } supply, { $chance }%, { $time })
warfront-ui-infiltrate-note = Every success brings back one more piece: whose flag flies there and what kind of place it is, then defence and hold, then how many units, then the full order of battle. Pieces stay good for { $turns } turns. The further from our lines the longer it takes. Forts, a faction's own home ground and above all its capital are very hard to get into. If they are caught the holder hears of it. People lent by members make it likelier to work.
warfront-ui-infiltrating = Agents are on their way in.
warfront-ui-battle-result-hidden = { $outcome } for the attacker.
warfront-ui-battle-hidden = None of ours were there, no details.
warfront-error-already-infiltrating = Agents are already on their way there.
warfront-error-no-room = No sector of ours has room for another unit.
warfront-notify-agents-caught = Agents were caught in { $sector }. The trail leads to { $faction }.
warfront-notify-agents-unknown = Agents were caught in { $sector }. Nobody knows who sent them.
warfront-result-infiltrate-good = Our agents are inside { $sector }: we now have { $level } of { $top } pieces of the picture. Reports for the next { $turns } turns.
warfront-result-infiltrate-bad = Our agents never reported back from { $sector }.
warfront-report-sector = { $sector }: held by { $owner }, { $units } units, { $soldiers } soldiers, { $ships } ships, hold { $hold }/{ $max }.

## missions out on the map

warfront-ui-distance = { $hops } jumps from Taypan
retinue-ui-site-option = { $sector } ({ $kind }, { $owner }, { $hops } jumps)
retinue-ui-mission-detail = { $time }, { $chance }%, { $xp } xp, { $reward } cr
retinue-ui-no-site = Nowhere on the map fits this mission right now.
retinue-mission-at = { $mission } at { $sector }
retinue-error-site = That mission can't be run there.
retinue-log-scouted = { $name } brought back a report on { $sector }.

## outer map places

warfront-ui-headquarters-of = Headquarters of { $owner }.
warfront-ui-headquarters = Far out on its own lanes, outside the war. No army marches on it or through it. Its agents set out along the lanes and spread a network from there.

warfront-sector-crescent = Taypan
warfront-sector-prometheus = Prometheus Shipyards
warfront-sector-dawnbreaker = Dawnbreaker Anchorage
warfront-sector-edelheim = Edelheim
warfront-sector-asterwald-yards = Asterwald Yards
warfront-sector-knights-muster = Knights' Muster
warfront-sector-burgher-exchange = Burgher Exchange
warfront-sector-remiels-archive = Remiel's Archive
warfront-sector-romaines-bastion = Saint Romaine's Bastion
warfront-sector-asterwald-belt = Asterwald Belt
warfront-sector-malpais = Malpais
warfront-sector-synod-crossing = Synod Crossing
warfront-sector-analliesse = Cinder Scar
warfront-sector-freeholder-reach = Freeholder Reach
warfront-sector-anchor-vaults = Anchor Vaults
warfront-sector-turning-field = Turning Field
warfront-sector-harbin = Harbin
warfront-sector-tatsumoto = Saltgate Market
warfront-sector-minutemen-watch = Greyhold Watch
warfront-sector-thukker-drydock = Thukker Drydock
warfront-sector-porodschok = Porodschok
warfront-sector-caravan-anchorage = Caravan Anchorage
warfront-sector-survey-belt = Survey Belt
warfront-sector-chengridz = Chengridz
warfront-sector-vaucelles-yards = Undercity Yards
warfront-sector-homeguard-depot = Homeguard Depot
warfront-sector-kanes-landing = Kane's Landing
warfront-sector-red-seam = Red Seam
warfront-sector-committee-hall = Committee Hall
warfront-sector-barricade-point = Barricade Point

warfront-region-asterwald = Asterwald
warfront-region-chengridz = Chengridz Rear
warfront-region-taypan = Taypan Approaches
warfront-region-malpais = Malpais March
warfront-region-porodschok = Porodschok Reach
warfront-region-free-lanes = Free Lanes

## warfront fog, intel pieces and the map legend
warfront-ui-overview = Overview
warfront-ui-selected = Selected sector
warfront-ui-selected-name = Selected: { $sector }
warfront-ui-select-hint = Click a sector on the map to see it here.
warfront-ui-orders = Orders
warfront-ui-intel = Intelligence: { $level }/{ $max } pieces
warfront-ui-intel-next-1 = Next piece: whose flag flies here and what kind of place it is.
warfront-ui-intel-next-2 = Next piece: its defence and how dug in it is.
warfront-ui-intel-next-3 = Next piece: how many units stand here.
warfront-ui-intel-next-4 = Next piece: the full order of battle, every unit and its strength.
warfront-ui-fog = In the fog. Nobody of ours knows whose flag flies here or what is there. Send agents in.
warfront-ui-unit-count = { $units } units stand here, what they are is not known yet.
warfront-owner-unknown = unknown
warfront-legend-show = Legend
warfront-legend-title = Legend (click to fold)
warfront-legend-crescent = Taypan, where the round is played
warfront-legend-fog = in the fog, nothing known
warfront-legend-units = units stationed (4 at most), ? = not counted
warfront-legend-hold = hold left, it falls at none
warfront-legend-pending = our offensive on the way
warfront-legend-agents = our agents on the way
warfront-legend-attack = attack in the last two turns, thick = taken
warfront-legend-march = our army on the march
warfront-report-sector-flag = { $sector }: held by { $owner }, { $kind }. (piece { $level }/{ $top })
warfront-report-sector-works = { $sector }: held by { $owner }, { $kind }, hold { $hold }/{ $max }. (piece { $level }/{ $top })
warfront-report-sector-count = { $sector }: held by { $owner }, { $kind }, hold { $hold }/{ $max }, { $units } units. (piece { $level }/{ $top })

# asking members for people by name
faction-ops-ui-personnel-closed = { $arrow } Ask members for agents
faction-ops-ui-personnel-set = { $arrow } Agents: { $count } wanted, { $invited } asked by name
faction-ops-ui-personnel-hint = Members answer from the Retinue program on their PDA. The operation waits up to 5 minutes for them, or launch it early from the Underway list.
faction-ops-ui-invite-heading = Ask somebody by name (they get a message):
faction-ops-ui-invite-none = Nobody else of ours is on shift.
faction-ops-ui-member = { $name } - best level { $level }, { $free } free
faction-ops-ui-member-busy = { $name } - nobody free right now
faction-ops-ui-invited = asked: { $names }
faction-ops-ui-invite = Ask
faction-ops-error-invite = They are not on shift with us, or were asked already.
faction-ops-notify-invite = { $leader } asks YOU to send somebody to { $operation }: level { $level }+, { $reward } cr each. Open the Retinue program on your PDA and lend one.
faction-ops-popup-invite = Your faction asks for one of your people. Check your PDA.
retinue-ui-request-invited = { $leader } asked you by name
faction-ops-ui-flow = Ordered operations wait here first (mustering, if people were asked for), then travel (underway). The result lands in Reports on the right and goes out on the faction radio.

# where an operation's result turns up
faction-ops-deliver-trade = You get: { $low }-{ $high } cr back for the { $price } cr stake when the run comes home, to whoever paid. If it goes bad, only part of the stake comes back.
faction-ops-deliver-intel = You get: 1 intel on that faction (sometimes 2) and a report on their treasury, members and holdings. The dirtier operations spend the intel. If it fails they may learn who sent the agents.
faction-ops-deliver-embezzle = You get: a tenth of their treasury, { $amount } cr at most, moved straight into ours.
faction-ops-deliver-sabotageworks = You get: the works on that territory stop for { $amount } minutes.
faction-ops-deliver-sabotagedefences = You get: turrets and fire control on that territory go dark for { $amount } minutes.
faction-ops-deliver-sabotagesupply = You get: that faction loses up to { $amount } supply and everything it has inbound lands 5 minutes later.
faction-ops-deliver-assault = You get: { $amount } hired soldiers in drop pods on that territory.
faction-ops-deliver-reinforce = You get: { $amount } soldiers in drop pods next to the home station mainframe, or on the territory picked.
faction-ops-deliver-arms = You get: a crate next to the home station mainframe with the picked guns ({ $guns }), each with its spare magazines.
faction-ops-deliver-personnel = You get: { $amount } soldiers in a drop pod next to the home station mainframe. They join whoever ordered them.
faction-ops-deliver-naval = You get: { $amount } picket drones over the territory picked.
faction-ops-deliver-funding = You get: { $amount } cr into the treasury.
faction-ops-deliver-offensive = Result: the battle is fought on the warfront map.
faction-ops-deliver-oreshipment = You get: { $crates } ore crates next to the home station mainframe, one for every 30 ore in stock, { $amount } at most.
faction-ops-deliver-infiltrate = Result: one more piece of intel on that sector, see Reports.

# warfront panel, short form
warfront-ui-turn-short = next turn { $time }
warfront-ui-overview-of = { $faction } war room
warfront-ui-supply-bar = Supply
warfront-ui-ore-bar = Ore
warfront-ui-income-short = Each turn: +{ $credits } cr, +{ $ore } ore, +{ $supply } supply
warfront-ui-income-note = Credits only come in while somebody of ours is on shift. Supply pays for units, offensives and support from outside.
warfront-ui-score-short = { $sectors } sectors, { $wins } won
warfront-ui-score-note = Sectors held by each side, and campaigns won. A side left with no sector loses the campaign.
warfront-ui-network-bar = Network
warfront-ui-network-income = Our networks skim { $credits } cr a turn.
warfront-ui-network-note = Agents set out from our headquarters along its lanes. Every infiltration that works leaves a network behind (up to { $max }), and the next sectors along can be reached from there. Networks keep an eye on their sector and skim a bit of its trade.
warfront-ui-owner-unknown = unknown flag
warfront-ui-capital = capital
warfront-ui-jumps = { $hops } jumps out
warfront-ui-fog-short = In the fog. Send agents in.
warfront-ui-yield-short = Pays { $credits } cr, { $ore } ore, { $supply } supply a turn
warfront-ui-region-short = Region { $region }, all held by: { $owner }
warfront-ui-intel-label = Intel
warfront-ui-intel-turns-short = good { $turns } more turns
warfront-ui-intel-network = our network is here
warfront-ui-units-show = Units
warfront-ui-units-hide = Hide
warfront-ui-out-of-network = Out of reach. Our agents can only go next to the headquarters or a network of ours.
warfront-ui-infiltrate-short = Infiltrate ({ $cost })
warfront-ui-attack-short = Attack ({ $supply } supply)
warfront-ui-raise-title = Raise a unit
warfront-ui-battles-show = Show
warfront-ui-battles-hide = Hide
warfront-ui-battles-count = Battles ({ $count })
warfront-ui-battle-losses = Attackers { $attackers }. Defenders { $defenders }.
warfront-ui-battle-side = { $before } > { $after } soldiers in { $units } units
warfront-error-out-of-network = Our agents cannot reach that far yet.
warfront-move-mustering = { $name }: waiting for people, { $time }
warfront-move-underway = { $name }: { $time } to go
warfront-legend-front = front line between two sides
warfront-legend-support = our support on the way in
warfront-legend-caravan = our caravan
warfront-legend-network = our agent network
warfront-ui-infiltrate-odds = Success chance { $chance }%, takes { $time }
warfront-ui-units-note = A unit is one formation, not one soldier: militia about 30 soldiers, line infantry 35, grenadiers 30, armour 20 crew, frigates 15 crew and 3 ships. The % is how much of it is still standing. A sector holds { $max } units at most.
faction-ops-error-invite-leader = Only whoever ordered the operation can ask people in.

# warships on the warfront
warfront-ship-name = { $ship } #{ $number }
warfront-ship-laid-down = { $ship } laid down at { $sector }.
warfront-error-no-yard = Ships are only built at our capital or a shipyard sector we hold.
warfront-error-unknown-ship = Our yards don't build that hull.
warfront-error-slips-full = All our slips are busy, wait for a ship to come off them.
warfront-ui-ship-count = { $ships } warships in orbit, what they are is not known yet.
warfront-ui-fleet = Fleet: { $ships }/{ $max } ships, power { $power }
warfront-ui-fleet-note = When a sector is attacked, the fleets meet first. Whoever loses orbit pulls back: an attacker driven off lands nobody, a defender driven off can't stop the landing. Ships also carry ground units: without them only 2 units can cross into an attack, every medium ship carries 1 more and every large one 2 more.
warfront-ui-ship = { $name } - { $strength }%{ $veterancy ->
    [0] { "" }
   *[other] , veteran { $veterancy }
}
warfront-ui-ship-detail = Fleet power { $power }, carries { $transport } more units into an attack, { $crew } aboard when brought into Taypan.
warfront-ui-deploy = Bring to Taypan
warfront-ui-deploy-note = Take this ship off the front and bring it into the sector where the round is played, with a crew you pick.
warfront-ui-yards-title = Shipyards
warfront-ui-yards-note = Warships are laid down at our capital or a shipyard sector we hold. They cost a lot of supply and ore, big hulls half again as much, and take 1 to 3 turns by size. Capital ships take 6 turns and a side may only have one, flying or on the slips. Three can be on the slips at once, and a yard that falls loses what was on it.
warfront-ui-slip = { $ship } at { $sector }: { $turns } turns left
warfront-ui-no-yard = We hold no capital or shipyard to build at.
warfront-ui-hull-option = { $ship } - { $supply } supply, { $ore } ore, { $turns } turns
warfront-error-flagship = We already have a capital ship flying or on the slips. Only one at a time.
warfront-ui-hull-option-flagship = { $ship } (capital ship) - { $supply } supply, { $ore } ore, { $turns } turns
warfront-ui-yard-option = at { $sector }
warfront-ui-build = Lay down
warfront-ui-space-won = Fleet battle won ({ $attackers } of our ships against { $defenders }), the landing went in.
warfront-ui-space-lost = Fleet battle lost ({ $attackers } ships against { $defenders }), nobody could land.
warfront-ui-space-won-hidden = The attacking fleet won in orbit.
warfront-ui-space-lost-hidden = The attacking fleet was driven off, nobody landed.
warfront-legend-ships = warships in orbit

# warships brought into Taypan
faction-ops-ship-deployment = Warship to Taypan
faction-ops-deliver-shipdeployment = Arrives: the ship comes out of FTL docked at the home station, crew at the helm.
faction-ops-result-ship = { $ship } came out of FTL at the home station with { $count } aboard. { $leader } is asked to take command.
warfront-error-no-ship = That ship isn't over one of our sectors any more.
warfront-error-crew = Every seat aboard needs a soldier role and a tier.
warfront-error-no-crew = Not enough soldiers stationed in that sector to crew it.
warfront-ui-deploy-heading = Crew for { $ship }: { $seats } aboard. The first seat is offered to you as captain, the rest to ghosts, and whoever nobody takes follows you as an NPC.
warfront-ui-seat-captain = Seat { $number }, captain ({ $price } cr)
warfront-ui-seat-crew = Seat { $number }, crew ({ $price } cr)
warfront-ui-deploy-cost = Crew { $price } cr, { $seats } soldiers out of the { $soldiers } stationed here
warfront-ui-deploy-cost-note = The ship leaves the front for good. The crew comes out of the soldiers stationed in this sector, the kit is paid for in credits. Veterans wear heavier hardsuits, the elite the best suits their side has and a vibro blade.
warfront-ui-deploy-send = Send it in
warfront-ui-deploy-cancel = Cancel
warfront-error-warship-limit = No more warships can be brought into Taypan this round.
warfront-ui-deploy-limit = Warships this round: { $left } of { $max } left
warfront-ui-deploy-limit-note = A side may bring { $max } warships into Taypan a round, the ones still on the way count. After one leaves the next has to wait { $minutes } minutes.
warfront-ui-deploy-wait = The next warship can leave in { $time }.
warfront-legend-warship = our warship on the way to Taypan
ship-crew-tier-standard = Standard
ship-crew-tier-veteran = Veteran
ship-crew-tier-elite = Elite
warship-crew-role-name = Crew of { $ship }
warship-crew-role-desc = { $name }, aboard the warship { $ship } that just came in off the outer war. Follow the captain.
warship-crew-role-rules = You are crew of your faction's warship. Serve your side and follow whoever commands the ship.
warship-command-title = Your warship is here
warship-command-text = { $ship } is docked at the home station. Take command as { $name }?
warship-command-note = Your own character falls asleep where it stands. The "Return to your body" action brings you back, and you wake up there if the captain dies. Say no and the seat goes to the ghosts.
warship-command-accept = Take command
warship-command-deny = Not now
warship-command-taken = You are in command. The crew nobody takes over falls in behind you.
warship-command-back = You wake up back in your own body.
warship-command-no-body = Your own body is gone, there is nothing to go back to.

## arms shipment picks

faction-ops-ui-arms-order = Order ({ $count }/{ $max })
faction-ops-ui-arms-line = { $caliber }, { $ammo } spare magazines, { $price } cr
faction-ops-error-arms-none = Pick at least one gun for the shipment.
faction-ops-error-arms-many = Three guns at most on one shipment.

## personal operations on the retinue pda program

retinue-ui-tab-roster = Retinue
retinue-ui-tab-personal = Personal ops
retinue-ui-personal = Personal operations
retinue-ui-personal-hint = Your own people on your own business, against anybody on shift, friend or foe. Hard and dangerous: if they are caught the target hears of it and may learn your name. A file on the target makes everything easier.
retinue-ui-personal-option = { $operation } (lv { $level }+)
retinue-ui-personal-needs = Needs level { $level }{ $rank ->
    [0] {""}
   *[other] , standing { $rank }
}. Costs { $price } cr, takes { $time }.
retinue-ui-personal-who = Target
retinue-ui-personal-by = Agent
retinue-ui-personal-target = { $name } ({ $faction }), guard { $guard }
retinue-ui-personal-target-filed = { $target }, on file
retinue-ui-personal-nobody = Nobody of yours is free.
retinue-ui-personal-no-targets = Nobody to go after.
retinue-ui-personal-chance = Chance { $chance }%, { $risk }% to be hurt if caught, { $exposure }% to give your name away.
retinue-ui-personal-send = Send
retinue-ui-personal-cooldown = Again in { $time }
retinue-ui-personal-underway = Underway
retinue-ui-personal-away = { $name }: { $operation }
retinue-ui-personal-against = { $operation } on { $target }
retinue-ui-personal-files = Files
retinue-ui-personal-file-left = good for { $time }

retinue-personal-dossier = Dossier
retinue-personal-dossier-desc = Watch them for a while: money, people, where they are. For an hour after, every other operation on them is easier.
retinue-personal-smear = Smear campaign
retinue-personal-smear-desc = Rumours in the right ears. They lose a quarter of their standing with their faction.
retinue-personal-theft = Account theft
retinue-personal-theft-desc = Get into their bank account and take a tenth of it, 20000 cr at most. The money comes back to your coffers.
retinue-personal-assassination = Assassination
retinue-personal-assassination-desc = A slow poison slipped into them. It kills in a few minutes unless a medic gets dylovene into them first.

retinue-error-personal-rank = Your standing with the faction is too low for that.
retinue-error-personal-round = Only while the shift is on.
retinue-error-personal-cooldown = You ordered that not long ago.
retinue-error-personal-target = That person is not around.
retinue-error-personal-shielded = Somebody tried that on them not long ago, they are on their guard.
retinue-error-personal-no-account = They have no account to get into.
retinue-error-personal-no-standing = They have no standing to ruin.

retinue-log-personal-cold = { $name } lost { $target }'s trail. { $operation } called off, the money is back in the coffers.
retinue-log-personal-bad = { $name } was caught at { $operation } on { $target } and got away.
retinue-log-personal-hurt = { $name } was caught at { $operation } on { $target } and came back wounded.
retinue-log-personal-dead = { $name } was caught at { $operation } on { $target } and did not come back.
retinue-log-personal-dossier = { $name } watched { $target }: { $faction }, { $balance } cr in the bank, { $people } people of their own (best lv { $level }), last seen at { $place }.
retinue-log-personal-theft = { $name } got into { $target }'s account: { $amount } cr in the coffers.
retinue-log-personal-theft-empty = { $name } got into { $target }'s account and found nothing worth taking.
retinue-log-personal-smear = { $name } ran the smear on { $target }: { $loss } merit gone.
retinue-log-personal-poison = { $name } got the poison into { $target }.
retinue-log-standing-lost = Your standing with the faction fell to { $rank }.
retinue-log-roster-cut = { $name } was paid off, only two may serve now. Their hire is back in the coffers.

retinue-personal-open-space = open space
retinue-personal-no-faction = no faction
retinue-personal-exposed = Word reaches you of who was behind it: { $name }.
retinue-personal-caught-dossier = You caught somebody watching you.
retinue-personal-caught-theft = Somebody tried to get into your bank account and was caught at it.
retinue-personal-caught-smear = Somebody was spreading lies about you. It did not stick.
retinue-personal-caught-assassination = An assassin came for you and was stopped.
retinue-personal-victim-theft = { $amount } cr were taken out of your account by somebody else.
retinue-personal-victim-smear = Rumours about you are going round. You lost { $loss } merit with your faction.
retinue-personal-victim-poison = A sharp sting at your neck. Your lips are going numb.

reagent-name-tetrodotoxin = tetrodotoxin
reagent-desc-tetrodotoxin = A nerve poison. Slow, but it kills without treatment.
reagent-effect-tetrodotoxin-numb = Your fingers are going numb.
