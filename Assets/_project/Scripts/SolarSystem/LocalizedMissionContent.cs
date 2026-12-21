using System.Collections.Generic;

/// <summary>English and Catalan names and ten distinct educational clues for each registered body.</summary>
public static class LocalizedMissionContent
{
    public sealed class Entry
    {
        public string EnglishName, CatalanName;
        public string[] English, Catalan;
    }

    static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();

    /// <summary>Looks up the translated content associated with a celestial identifier.</summary>
    public static bool TryGet(string id, out Entry entry) => Entries.TryGetValue(id, out entry);

    /// <summary>Registers matching English and Catalan text banks.</summary>
    static void Add(string id, string englishName, string catalanName, string english, string catalan)
    {
        Entries.Add(id, new Entry { EnglishName = englishName, CatalanName = catalanName,
            English = english.Split('|'), Catalan = catalan.Split('|') });
    }

    /// <summary>Initializes the complete set of localized educational content.</summary>
    static LocalizedMissionContent()
    {
        Add("Mercury", "Mercury", "Mercuri",
            "is the closest planet to the Sun|is the smallest planet|has no natural moons|orbits the Sun in about 88 days|has extreme temperature swings|has a heavily cratered surface|has a large metallic core|was visited by MESSENGER|has a very thin exosphere|is named after the Roman messenger god",
            "és el planeta més proper al Sol|és el planeta més petit|no té satèl·lits naturals|orbita el Sol en uns 88 dies|experimenta canvis extrems de temperatura|té una superfície plena de cràters|té un nucli metàl·lic molt gran|va ser visitat per la sonda MESSENGER|té una exosfera molt tènue|porta el nom del déu missatger romà");

        Add("Venus", "Venus", "Venus",
            "is the second planet from the Sun|is the hottest planet|has a dense carbon dioxide atmosphere|rotates in the opposite direction to most planets|has a day longer than its year|has no natural moons|is similar in size to Earth|is covered in sulfuric acid clouds|was mapped by Magellan's radar|is named after the Roman goddess of love",
            "és el segon planeta des del Sol|és el planeta més calent|té una atmosfera densa de diòxid de carboni|gira en sentit contrari a la majoria dels planetes|té un dia més llarg que el seu any|no té satèl·lits naturals|té una mida semblant a la Terra|està cobert de núvols d'àcid sulfúric|va ser cartografiat amb el radar de Magellan|porta el nom de la deessa romana de l'amor");

        Add("Earth", "Earth", "la Terra",
            "is the third planet from the Sun|has one natural moon|has liquid oceans on its surface|has an atmosphere dominated by nitrogen|orbits the Sun in about 365 days|rotates in about 24 hours|has a magnetic field|has continents and oceans|is the only world known to support life|has seasons caused by its axial tilt",
            "és el tercer planeta des del Sol|té un satèl·lit natural|té oceans líquids a la superfície|té una atmosfera dominada pel nitrogen|orbita el Sol en uns 365 dies|gira sobre si mateixa en unes 24 hores|té un camp magnètic|té continents i oceans|és l'únic món conegut que alberga vida|té estacions causades per la inclinació del seu eix");

        Add("Moon", "the Moon", "la Lluna",
            "is Earth's only natural satellite|was visited by Apollo 11|shows nearly the same side to Earth|has dark plains known as maria|has a diameter of about 3,474 km|orbits Earth in about 27.3 days|causes much of Earth's tides|has roughly one sixth of Earth's surface gravity|has many impact craters|has regions of permanent shadow near its poles",
            "és l'únic satèl·lit natural de la Terra|va ser visitada per l'Apollo 11|mostra gairebé sempre la mateixa cara a la Terra|té planes fosques conegudes com a mars|té un diàmetre d'uns 3.474 km|orbita la Terra en uns 27,3 dies|causa bona part de les marees terrestres|té aproximadament una sisena part de la gravetat superficial terrestre|té molts cràters d'impacte|té zones d'ombra permanent prop dels pols");

        Add("Mars", "Mars", "Mart",
            "is known as the red planet|is the fourth planet from the Sun|has two moons named Phobos and Deimos|hosts Olympus Mons|has the Valles Marineris canyon system|has a thin atmosphere of carbon dioxide|has polar ice caps|has been explored by the rover Perseverance|takes about 687 days to orbit the Sun|is named after the Roman god of war",
            "és conegut com el planeta vermell|és el quart planeta des del Sol|té dues llunes anomenades Fobos i Deimos|té el mont Olimp|té el sistema de canyons Valles Marineris|té una atmosfera tènue de diòxid de carboni|té casquets polars de gel|ha estat explorat pel vehicle Perseverance|triga uns 687 dies a orbitar el Sol|porta el nom del déu romà de la guerra");

        Add("Jupiter", "Jupiter", "Júpiter",
            "is the largest planet in the solar system|has the Great Red Spot|is the fifth planet from the Sun|has four large Galilean moons|is mainly made of hydrogen and helium|has a day of about ten hours|has a powerful magnetic field|has faint rings|was visited by the Juno spacecraft|orbits the Sun in about twelve years",
            "és el planeta més gran del sistema solar|té la Gran Taca Vermella|és el cinquè planeta des del Sol|té quatre grans satèl·lits galileians|està format principalment per hidrogen i heli|té un dia d'unes deu hores|té un camp magnètic molt potent|té anells tènues|va ser visitat per la sonda Juno|orbita el Sol en uns dotze anys");

        Add("Saturn", "Saturn", "Saturn",
            "has the most prominent system of rings|is the sixth planet from the Sun|has a moon called Titan|has a hexagonal cloud pattern at its north pole|is mainly composed of hydrogen and helium|has rings made mostly of ice particles|has a density lower than water|was explored by Cassini|orbits the Sun in about 29.5 years|has a moon with water jets named Enceladus",
            "té el sistema d'anells més destacat|és el sisè planeta des del Sol|té una lluna anomenada Tità|té un patró de núvols hexagonal al pol nord|està format principalment per hidrogen i heli|té anells formats sobretot per partícules de gel|té una densitat inferior a la de l'aigua|va ser explorat per Cassini|orbita el Sol en uns 29,5 anys|té una lluna amb dolls d'aigua anomenada Encèlad");

        Add("Uranus", "Uranus", "Urà",
            "is the seventh planet from the Sun|rotates almost on its side|has a blue-green color associated with methane|is an ice giant|was discovered by William Herschel in 1781|has dark rings|has five major moons including Miranda|was visited by Voyager 2 in 1986|orbits the Sun in about 84 years|has an axial tilt of about 98 degrees",
            "és el setè planeta des del Sol|gira gairebé de costat|té un color blau verdós relacionat amb el metà|és un gegant de gel|va ser descobert per William Herschel el 1781|té anells foscos|té cinc llunes principals, entre elles Miranda|va ser visitat per Voyager 2 el 1986|orbita el Sol en uns 84 anys|té una inclinació axial d'uns 98 graus");

        Add("Neptune", "Neptune", "Neptú",
            "is the outermost of the eight planets|is an ice giant beyond Uranus|has extremely fast winds|has Triton as its largest moon|was predicted mathematically before its discovery in 1846|was visited by Voyager 2 in 1989|has faint rings and arcs|orbits the Sun in about 165 years|has a blue appearance associated with atmospheric methane|is named after the Roman god of the sea",
            "és el més exterior dels vuit planetes|és un gegant de gel situat més enllà d'Urà|té vents extremadament ràpids|té Tritó com a satèl·lit més gran|es va predir matemàticament abans de descobrir-lo el 1846|va ser visitat per Voyager 2 el 1989|té anells i arcs tènues|orbita el Sol en uns 165 anys|té un aspecte blau relacionat amb el metà atmosfèric|porta el nom del déu romà del mar");

        Add("Io", "Io", "Ió",
            "is the most volcanically active body in the solar system|is the innermost of Jupiter's Galilean moons|has colorful sulfur deposits|was discovered by Galileo in 1610|orbits Jupiter in about 1.77 days|is heated by tidal forces|has plumes from active volcanoes|has a diameter of about 3,643 km|shares an orbital resonance with Europa and Ganymede|has a volcano called Loki Patera",
            "és el cos amb més activitat volcànica del sistema solar|és la més interna de les llunes galileianes de Júpiter|té dipòsits de sofre de diversos colors|va ser descobert per Galileu el 1610|orbita Júpiter en uns 1,77 dies|s'escalfa per forces de marea|té plomalls procedents de volcans actius|té un diàmetre d'uns 3.643 km|comparteix una ressonància orbital amb Europa i Ganimedes|té un volcà anomenat Loki Patera");

        Add("Europa", "Europa", "Europa",
            "is a Galilean moon of Jupiter with an icy surface|probably has a salty ocean beneath its ice|was discovered in 1610|has long dark fractures across its surface|is smaller than Earth's Moon|orbits Jupiter in about 3.55 days|is heated by tidal forces from Jupiter|is the target of the Europa Clipper mission|has relatively few large craters|orbits between Io and Ganymede",
            "és una lluna galileiana de Júpiter amb una superfície gelada|probablement té un oceà salat sota el gel|va ser descoberta el 1610|té llargues fractures fosques a la superfície|és més petita que la Lluna terrestre|orbita Júpiter en uns 3,55 dies|s'escalfa per les forces de marea de Júpiter|és l'objectiu de la missió Europa Clipper|té relativament pocs cràters grans|orbita entre Ió i Ganimedes");

        Add("Ganymede", "Ganymede", "Ganimedes",
            "is the largest moon in the solar system|is larger than Mercury|has its own magnetic field|is a Galilean moon discovered in 1610|probably contains a subsurface ocean|orbits Jupiter in about 7.15 days|has alternating bright and dark terrain|has a diameter of about 5,268 km|is a major target of ESA's Juice mission|orbits between Europa and Callisto",
            "és la lluna més gran del sistema solar|és més gran que Mercuri|té un camp magnètic propi|és una lluna galileiana descoberta el 1610|probablement conté un oceà subterrani|orbita Júpiter en uns 7,15 dies|té terrenys clars i foscos alternats|té un diàmetre d'uns 5.268 km|és un objectiu principal de la missió Juice de l'ESA|orbita entre Europa i Cal·listo");

        Add("Callisto", "Callisto", "Cal·listo",
            "is the outermost of Jupiter's Galilean moons|has a very heavily cratered surface|was discovered in 1610|has an impact structure named Valhalla|orbits Jupiter in about 16.7 days|has a diameter of about 4,821 km|is Jupiter's second-largest moon|may possess a deep subsurface ocean|contains rock and ice|is named after a companion of Artemis in Greek mythology",
            "és la més exterior de les llunes galileianes de Júpiter|té una superfície molt crateritzada|va ser descobert el 1610|té una estructura d'impacte anomenada Valhalla|orbita Júpiter en uns 16,7 dies|té un diàmetre d'uns 4.821 km|és el segon satèl·lit més gran de Júpiter|pot tenir un oceà subterrani profund|conté roca i gel|porta el nom d'una companya d'Àrtemis de la mitologia grega");

        Add("Enceladus", "Enceladus", "Encèlad",
            "is a small icy moon of Saturn that ejects water into space|feeds Saturn's E ring with icy material|has tiger-stripe fractures near its south pole|has a global subsurface ocean|was discovered by William Herschel in 1789|has a diameter of about 504 km|orbits Saturn in about 1.37 days|was studied closely by Cassini|has a very bright icy surface|has water vapor and ice in its plumes",
            "és una petita lluna gelada de Saturn que expulsa aigua a l'espai|alimenta l'anell E de Saturn amb material gelat|té fractures anomenades ratlles de tigre prop del pol sud|té un oceà global subterrani|va ser descobert per William Herschel el 1789|té un diàmetre d'uns 504 km|orbita Saturn en uns 1,37 dies|va ser estudiat de prop per Cassini|té una superfície gelada molt brillant|té vapor d'aigua i gel als seus dolls");

        Add("Titan", "Titan", "Tità",
            "is Saturn's largest moon|has a dense nitrogen-rich atmosphere|has lakes and seas of liquid methane and ethane|was visited by the Huygens lander|was discovered by Christiaan Huygens in 1655|is larger than Mercury|orbits Saturn in about sixteen days|has a thick orange haze|has dunes made of organic material|is a target of NASA's Dragonfly mission",
            "és la lluna més gran de Saturn|té una atmosfera densa rica en nitrogen|té llacs i mars de metà i età líquids|va ser visitat per la sonda d'aterratge Huygens|va ser descobert per Christiaan Huygens el 1655|és més gran que Mercuri|orbita Saturn en uns setze dies|té una boirina taronja espessa|té dunes fetes de material orgànic|és l'objectiu de la missió Dragonfly de la NASA");

        Add("Triton", "Triton", "Tritó",
            "is Neptune's largest moon|orbits Neptune in a retrograde direction|was discovered by William Lassell in 1846|probably originated in the Kuiper Belt|has nitrogen ice on its surface|was visited by Voyager 2 in 1989|has active geyser-like plumes|orbits Neptune in about 5.9 days|has a diameter of about 2,707 km|has an extremely cold surface",
            "és la lluna més gran de Neptú|orbita Neptú en sentit retrògrad|va ser descobert per William Lassell el 1846|probablement es va originar al cinturó de Kuiper|té gel de nitrogen a la superfície|va ser visitat per Voyager 2 el 1989|té plomalls actius semblants a guèisers|orbita Neptú en uns 5,9 dies|té un diàmetre d'uns 2.707 km|té una superfície extremadament freda");

        Add("Ceres", "Ceres", "Ceres",
            "is the largest object in the main asteroid belt|orbits between Mars and Jupiter|was discovered by Giuseppe Piazzi in 1801|was visited by NASA's Dawn spacecraft|has bright salt deposits in Occator crater|has a diameter of about 939 km|is the only recognized dwarf planet in the main asteroid belt|orbits the Sun in about 4.6 years|contains water ice and salts|is named after the Roman goddess of agriculture",
            "és l'objecte més gran del cinturó principal d'asteroides|orbita entre Mart i Júpiter|va ser descobert per Giuseppe Piazzi el 1801|va ser visitat per la sonda Dawn de la NASA|té dipòsits brillants de sals al cràter Occator|té un diàmetre d'uns 939 km|és l'únic planeta nan reconegut del cinturó principal|orbita el Sol en uns 4,6 anys|conté gel d'aigua i sals|porta el nom de la deessa romana de l'agricultura");

        Add("Eris", "Eris", "Eris",
            "is a distant dwarf planet more massive than Pluto|has a moon named Dysnomia|was announced in 2005|has a very eccentric orbit|orbits the Sun in roughly 559 years|has a diameter of about 2,326 km|has a highly reflective icy surface|is named after the Greek goddess of discord|helped prompt the 2006 planet classification debate|has an orbit inclined about 44 degrees",
            "és un planeta nan llunyà més massiu que Plutó|té una lluna anomenada Disnòmia|va ser anunciat el 2005|té una òrbita molt excèntrica|orbita el Sol en uns 559 anys|té un diàmetre d'uns 2.326 km|té una superfície gelada molt reflectora|porta el nom de la deessa grega de la discòrdia|va contribuir al debat del 2006 sobre la classificació dels planetes|té una òrbita inclinada uns 44 graus");

        Add("Haumea", "Haumea", "Haumea",
            "has a very elongated shape|rotates in less than four hours|has moons called Hi'iaka and Namaka|has a ring discovered in 2017|belongs to the Kuiper Belt|is named after a Hawaiian goddess|has a surface rich in water ice|has a longest axis of about 2,322 km|orbits the Sun in about 284 years|is associated with a family of icy objects",
            "té una forma molt allargada|gira sobre si mateix en menys de quatre hores|té llunes anomenades Hi'iaka i Namaka|té un anell descobert el 2017|pertany al cinturó de Kuiper|porta el nom d'una deessa hawaiana|té una superfície rica en gel d'aigua|té un eix major d'uns 2.322 km|orbita el Sol en uns 284 anys|està associat a una família d'objectes gelats");

        Add("Makemake", "Makemake", "Makemake",
            "is one of the larger dwarf planets in the Kuiper Belt|was discovered in 2005 around Easter|is named after a deity of the Rapa Nui people|has a small moon nicknamed MK 2|has reddish surface material|has methane ice on its surface|has a diameter of about 1,430 km|is very bright for a distant Kuiper Belt object|orbits the Sun in roughly 306 years|was recognized as a dwarf planet in 2008",
            "és un dels planetes nans més grans del cinturó de Kuiper|va ser descobert el 2005 prop de Pasqua|porta el nom d'una divinitat del poble rapanui|té una petita lluna anomenada informalment MK 2|té material superficial vermellós|té gel de metà a la superfície|té un diàmetre d'uns 1.430 km|és molt brillant per ser un objecte llunyà del cinturó de Kuiper|orbita el Sol en uns 306 anys|va ser reconegut com a planeta nan el 2008");

        Add("Phobos", "Phobos", "Fobos",
            "is the larger moon of Mars|orbits closer to Mars than Deimos|was discovered by Asaph Hall in 1877|has a large crater called Stickney|orbits Mars in less than eight hours|is slowly approaching Mars|has long surface grooves|has a mean diameter near 22 km|is named after the Greek personification of fear|can appear to rise in the west from Mars",
            "és la lluna més gran de Mart|orbita més a prop de Mart que Deimos|va ser descobert per Asaph Hall el 1877|té un gran cràter anomenat Stickney|orbita Mart en menys de vuit hores|s'acosta lentament a Mart|té llargs solcs a la superfície|té un diàmetre mitjà d'uns 22 km|porta el nom de la personificació grega de la por|pot semblar que surt per l'oest des de Mart");

        Add("Deimos", "Deimos", "Deimos",
            "is the smaller moon of Mars|orbits farther from Mars than Phobos|was the first Martian moon discovered by Asaph Hall|has a mean diameter near 12 km|takes about 30 hours to orbit Mars|has a smoother surface than Phobos|has craters named Swift and Voltaire|is named after the Greek personification of terror|orbits about 23,457 km from the center of Mars|is the outermost moon of the red planet",
            "és la lluna més petita de Mart|orbita més lluny de Mart que Fobos|va ser la primera lluna marciana descoberta per Asaph Hall|té un diàmetre mitjà d'uns 12 km|triga unes 30 hores a orbitar Mart|té una superfície més suau que Fobos|té cràters anomenats Swift i Voltaire|porta el nom de la personificació grega del terror|orbita a uns 23.457 km del centre de Mart|és la lluna més exterior del planeta vermell");

        Add("Metis", "Metis", "Metis",
            "is Jupiter's innermost known moon|completes an orbit in about seven hours|has a mean diameter near 43 km|orbits about 128,000 km from Jupiter's center|supplies dust to Jupiter's main ring along with Adrastea|is larger than nearby Adrastea|was identified in Voyager 1 images in 1979|is named after the first wife of Zeus|orbits Jupiter faster than the planet rotates|has the shortest orbit period of Jupiter's regular moons",
            "és la lluna coneguda més interna de Júpiter|completa una òrbita en unes set hores|té un diàmetre mitjà d'uns 43 km|orbita a uns 128.000 km del centre de Júpiter|aporta pols a l'anell principal de Júpiter juntament amb Adrastea|és més gran que la veïna Adrastea|va ser identificat en imatges de Voyager 1 el 1979|porta el nom de la primera esposa de Zeus|orbita Júpiter més ràpid del que gira el planeta|té el període orbital més curt de les llunes regulars de Júpiter");

        Add("Adrastea", "Adrastea", "Adrastea",
            "is the smallest of Jupiter's four inner moons|orbits immediately beyond Metis|has a mean diameter near 16 km|lies at the outer edge of Jupiter's main ring|takes about 7.16 hours to orbit Jupiter|was discovered in Voyager 2 images in 1979|is named after a nymph linked to Zeus's childhood|orbits about 129,000 km from Jupiter's center|is Jupiter's second-innermost moon|has the designation Jupiter XV",
            "és la més petita de les quatre llunes internes de Júpiter|orbita immediatament més enllà de Metis|té un diàmetre mitjà d'uns 16 km|es troba a la vora exterior de l'anell principal de Júpiter|triga unes 7,16 hores a orbitar Júpiter|va ser descoberta en imatges de Voyager 2 el 1979|porta el nom d'una nimfa vinculada a la infantesa de Zeus|orbita a uns 129.000 km del centre de Júpiter|és la segona lluna més interna de Júpiter|té la designació Júpiter XV");

        Add("Amalthea", "Amalthea", "Amaltea",
            "is the largest of Jupiter's four inner moons|was discovered by Edward Emerson Barnard in 1892|has a reddish color|has a mean diameter near 167 km|orbits about 181,400 km from Jupiter's center|completes an orbit in about twelve hours|supplies dust to one of Jupiter's gossamer rings|is named after Zeus's nurse|has a density close to that of water|was the fifth moon of Jupiter to be discovered",
            "és la més gran de les quatre llunes internes de Júpiter|va ser descoberta per Edward Emerson Barnard el 1892|té un color vermellós|té un diàmetre mitjà d'uns 167 km|orbita a uns 181.400 km del centre de Júpiter|completa una òrbita en unes dotze hores|aporta pols a un dels anells difusos de Júpiter|porta el nom de la dida de Zeus|té una densitat pròxima a la de l'aigua|va ser la cinquena lluna de Júpiter descoberta");

        Add("Thebe", "Thebe", "Tebe",
            "is the outermost of Jupiter's four inner moons|has a mean diameter near 99 km|orbits between Amalthea and Io|orbits about 221,900 km from Jupiter's center|takes about sixteen hours to orbit Jupiter|was identified in Voyager 1 images in 1979|supplies dust to Jupiter's outer gossamer ring|has a crater named Zethus|has the designation Jupiter XIV|is the second-largest of Jupiter's four inner moons",
            "és la més exterior de les quatre llunes internes de Júpiter|té un diàmetre mitjà d'uns 99 km|orbita entre Amaltea i Ió|orbita a uns 221.900 km del centre de Júpiter|triga unes setze hores a orbitar Júpiter|va ser identificada en imatges de Voyager 1 el 1979|aporta pols a l'anell difús exterior de Júpiter|té un cràter anomenat Zethus|té la designació Júpiter XIV|és la segona més gran de les quatre llunes internes de Júpiter");

        Add("Mimas", "Mimas", "Mimas",
            "has a giant crater named Herschel|resembles a spherical space station from science fiction|is an icy moon of Saturn about 396 km across|was discovered by William Herschel in 1789|orbits Saturn in less than one Earth day|influences the Cassini Division through orbital resonance|orbits closer to Saturn than Enceladus|has an impact crater about 130 km wide|orbits about 186,000 km from Saturn's center|is named after a giant in Greek mythology",
            "té un cràter enorme anomenat Herschel|recorda una estació espacial esfèrica de la ciència-ficció|és una lluna gelada de Saturn d'uns 396 km|va ser descobert per William Herschel el 1789|orbita Saturn en menys d'un dia terrestre|influeix en la divisió de Cassini mitjançant una ressonància orbital|orbita més a prop de Saturn que Encèlad|té un cràter d'impacte d'uns 130 km d'amplada|orbita a uns 186.000 km del centre de Saturn|porta el nom d'un gegant de la mitologia grega");

        Add("Tethys", "Tethys", "Tetis",
            "has a huge crater named Odysseus|has a canyon named Ithaca Chasma|orbits about 295,000 km from Saturn's center|has a diameter near 1,062 km|was discovered by Giovanni Domenico Cassini in 1684|orbits Saturn in less than two Earth days|has two orbital companions called Telesto and Calypso|is composed mostly of water ice|is named after the mythological wife of Oceanus|orbits between Enceladus and Dione",
            "té un cràter enorme anomenat Odisseu|té un canyó anomenat Ithaca Chasma|orbita a uns 295.000 km del centre de Saturn|té un diàmetre d'uns 1.062 km|va ser descoberta per Giovanni Domenico Cassini el 1684|orbita Saturn en menys de dos dies terrestres|té dos companys orbitals anomenats Telesto i Calipso|està formada sobretot per gel d'aigua|porta el nom de l'esposa mitològica d'Oceà|orbita entre Encèlad i Dione");

        Add("Miranda", "Miranda", "Miranda",
            "is the smallest of Uranus's five major moons|is the innermost of Uranus's five major moons|was discovered by Gerard Kuiper in 1948|has the enormous cliff Verona Rupes|has three geological regions called coronae|has a diameter near 472 km|orbits Uranus in about 1.4 days|is named after Prospero's daughter in Shakespeare's play|was photographed closely by Voyager 2 in 1986|orbits about 129,846 km from Uranus's center",
            "és la més petita de les cinc llunes principals d'Urà|és la més interna de les cinc llunes principals d'Urà|va ser descoberta per Gerard Kuiper el 1948|té l'enorme penya-segat Verona Rupes|té tres regions geològiques anomenades corones|té un diàmetre d'uns 472 km|orbita Urà en uns 1,4 dies|porta el nom de la filla de Pròsper en una obra de Shakespeare|va ser fotografiada de prop per Voyager 2 el 1986|orbita a uns 129.846 km del centre d'Urà");

        Add("Ariel", "Ariel", "Ariel",
            "is the brightest of Uranus's major moons|was discovered by William Lassell in 1851 along with Umbriel|orbits between Miranda and Umbriel|has a diameter near 1,158 km|orbits Uranus in about 2.5 days|has an interconnected system of valleys|is named after a spirit associated with Shakespeare's The Tempest|orbits about 190,929 km from Uranus's center|has fewer large craters than Umbriel|is slightly smaller than Umbriel but much brighter",
            "és la més brillant de les llunes principals d'Urà|va ser descobert per William Lassell el 1851 juntament amb Umbriel|orbita entre Miranda i Umbriel|té un diàmetre d'uns 1.158 km|orbita Urà en uns 2,5 dies|té un sistema de valls interconnectades|porta el nom d'un esperit relacionat amb La tempesta de Shakespeare|orbita a uns 190.929 km del centre d'Urà|té menys cràters grans que Umbriel|és lleugerament més petit que Umbriel però molt més brillant");

        Add("Umbriel", "Umbriel", "Umbriel",
            "is the darkest of Uranus's five major moons|has a bright ring inside a crater named Wunda|was discovered in 1851 by William Lassell along with Ariel|orbits between Ariel and Titania|has a diameter near 1,169 km|takes just over four days to orbit Uranus|orbits about 266,000 km from Uranus's center|has a heavily cratered ancient surface|is named after a character in a poem by Alexander Pope|is slightly larger but much darker than Ariel",
            "és la més fosca de les cinc llunes principals d'Urà|té un anell brillant dins del cràter Wunda|va ser descobert el 1851 per William Lassell juntament amb Ariel|orbita entre Ariel i Titània|té un diàmetre d'uns 1.169 km|triga poc més de quatre dies a orbitar Urà|orbita a uns 266.000 km del centre d'Urà|té una superfície antiga plena de cràters|porta el nom d'un personatge d'un poema d'Alexander Pope|és lleugerament més gran però molt més fosc que Ariel");

        Add("Titania", "Titania", "Titània",
            "is the largest moon of Uranus|was discovered by William Herschel in 1787 along with Oberon|has a diameter near 1,578 km|is named after Shakespeare's fairy queen|has a canyon system named Messina Chasmata|orbits Uranus in about 8.7 days|orbits about 436,298 km from Uranus's center|orbits between Umbriel and Oberon|is larger than Oberon but closer to Uranus|has long fractures across its icy surface",
            "és la lluna més gran d'Urà|va ser descoberta per William Herschel el 1787 juntament amb Oberó|té un diàmetre d'uns 1.578 km|porta el nom de la reina de les fades de Shakespeare|té un sistema de canyons anomenat Messina Chasmata|orbita Urà en uns 8,7 dies|orbita a uns 436.298 km del centre d'Urà|orbita entre Umbriel i Oberó|és més gran que Oberó però està més a prop d'Urà|té llargues fractures a la superfície gelada");

        Add("Oberon", "Oberon", "Oberó",
            "is the outermost of Uranus's five major moons|is the second-largest moon of Uranus|was discovered by William Herschel in 1787 along with Titania|has a diameter near 1,523 km|orbits Uranus in about 13.5 days|has craters named Hamlet and Macbeth|is named after Shakespeare's fairy king|has dark material on some crater floors|orbits about 583,500 km from Uranus's center|is smaller and farther out than Titania",
            "és la més exterior de les cinc llunes principals d'Urà|és la segona lluna més gran d'Urà|va ser descobert per William Herschel el 1787 juntament amb Titània|té un diàmetre d'uns 1.523 km|orbita Urà en uns 13,5 dies|té cràters anomenats Hamlet i Macbeth|porta el nom del rei de les fades de Shakespeare|té material fosc al fons d'alguns cràters|orbita a uns 583.500 km del centre d'Urà|és més petit i més llunyà que Titània");

        Add("Proteus", "Proteus", "Proteu",
            "is Neptune's second-largest moon after Triton|was discovered in 1989 by Voyager 2|is a dark irregular moon about 416 km across|orbits about 117,700 km from Neptune's center|completes an orbit in about 27 hours|has a large crater named Pharos|is named after a shape-shifting sea god|orbits closer to Neptune than Triton|is larger than Nereid|has the designation Neptune VIII",
            "és la segona lluna més gran de Neptú després de Tritó|va ser descobert el 1989 per Voyager 2|és una lluna fosca i irregular d'uns 416 km|orbita a uns 117.700 km del centre de Neptú|completa una òrbita en unes 27 hores|té un gran cràter anomenat Pharos|porta el nom d'un déu marí que canviava de forma|orbita més a prop de Neptú que Tritó|és més gran que Nereida|té la designació Neptú VIII");

        Add("Dysnomia", "Dysnomia", "Disnòmia",
            "is the only known moon of Eris|was discovered in 2005|orbits Eris in about 15.8 days|has an estimated diameter near 700 km|is much darker than Eris|is named after the mythological daughter of Eris|helped astronomers estimate the mass of Eris|orbits about 37,350 km from Eris's center|was observed using the Keck Observatory|orbits a dwarf planet more massive than Pluto",
            "és l'única lluna coneguda d'Eris|va ser descoberta el 2005|orbita Eris en uns 15,8 dies|té un diàmetre estimat d'uns 700 km|és molt més fosca que Eris|porta el nom de la filla mitològica d'Eris|va ajudar a estimar la massa d'Eris|orbita a uns 37.350 km del centre d'Eris|va ser observada amb l'observatori Keck|orbita un planeta nan més massiu que Plutó");

        Add("Pluto", "Pluto", "Plutó",
            "was discovered by Clyde Tombaugh in 1930|was reclassified as a dwarf planet in 2006|has a bright heart-shaped region|has a large moon named Charon|was visited by New Horizons in July 2015|takes about 248 years to orbit the Sun|has five known moons including Nix and Hydra|has a thin nitrogen atmosphere|is named after the Roman god of the underworld|has a nitrogen ice plain called Sputnik Planitia",
            "va ser descobert per Clyde Tombaugh el 1930|va ser reclassificat com a planeta nan el 2006|té una regió brillant en forma de cor|té una gran lluna anomenada Caront|va ser visitat per New Horizons el juliol del 2015|triga uns 248 anys a orbitar el Sol|té cinc llunes conegudes, entre elles Nix i Hidra|té una atmosfera tènue de nitrogen|porta el nom del déu romà de l'inframon|té una plana de gel de nitrogen anomenada Sputnik Planitia");
    }
}
