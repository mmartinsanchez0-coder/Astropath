using System.Collections.Generic;

/// <summary>
/// Textos de las misiones: nombre, tipo, 10 pistas y 10 datos curiosos por cuerpo.
/// Las pistas continúan la frase "Aterriza en el planeta que..." (van en minúscula, sin punto).
/// Los datos curiosos se muestran al llegar a un cuerpo.
/// </summary>
public static class MissionContent
{
    class Entry
    {
        public string Name;     // con artículo si lo lleva: "la Tierra", "Marte"
        public string Kind;     // "el planeta", "el satélite", "el planeta enano"
        public string[] Hints;
        public string[] Facts;
    }

    static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();
    static readonly System.Random Rng = new System.Random();

    static readonly string[] SunFacts =
    {
        "El Sol contiene el 99,86 % de la masa de todo el sistema solar.",
        "La luz del Sol tarda unos 8 minutos y 20 segundos en llegar a la Tierra.",
        "En su núcleo la temperatura supera los 15 millones de grados."
    };

    static readonly HashSet<string> MainMoons = new HashSet<string>
        { "Moon", "Io", "Europa", "Ganymede", "Callisto", "Titan", "Triton",
          "Phobos", "Deimos", "Mimas", "Tethys", "Miranda", "Ariel", "Umbriel",
          "Titania", "Oberon", "Proteus" };

    /// <summary>
    /// Returns the minimum mission level for the specified body.
    /// </summary>
    public static int LevelOf(string id)
    {
        Entry e;
        if (!Entries.TryGetValue(id, out e)) return 3;
        if (e.Kind == "el planeta") return 1;
        if (e.Kind == "el satélite" && MainMoons.Contains(id)) return 2;
        return 3;
    }

    /// <summary>
    /// Returns the display name with any leading Spanish article removed.
    /// </summary>
    public static string GetShortName(string id)
    {
        string n = GetName(id);
        if (n.StartsWith("the ")) return n.Substring(4);
        return n.StartsWith("la ") || n.StartsWith("el ") ? n.Substring(3) : n;
    }

    /// <summary>
    /// Returns the Spanish display name or the original identifier when the body is unknown.
    /// </summary>
    public static string GetName(string id)
    {
        if (LocalizedMissionContent.TryGet(id, out var translated) &&
            Localization.Current != Localization.Language.Spanish)
            return Localization.Current == Localization.Language.English ? translated.EnglishName : translated.CatalanName;
        Entry e; return Entries.TryGetValue(id, out e) ? e.Name : id;
    }

    /// <summary>
    /// Returns the Spanish phrase used to describe the destination type in the briefing.
    /// </summary>
    public static string GetKindPhrase(string id)
    {
        if (!Entries.TryGetValue(id, out Entry e)) return Localization.Text("el cuerpo", "the body", "el cos");
        switch (e.Kind)
        {
            case "el planeta": return Localization.Text(e.Kind, "the planet", "el planeta");
            case "el satélite": return Localization.Text(e.Kind, "the moon", "el satèl·lit");
            case "el planeta enano": return Localization.Text(e.Kind, "the dwarf planet", "el planeta nan");
            default: return e.Kind;
        }
    }

    /// <summary>
    /// Checks whether the body is registered as a dwarf planet.
    /// </summary>
    public static bool IsDwarfPlanet(string id)
    {
        Entry e; return Entries.TryGetValue(id, out e) && e.Kind == "el planeta enano";
    }

    /// <summary>
    /// Checks whether mission clues exist for the specified body.
    /// </summary>
    public static bool HasHints(string id)
    {
        Entry e; return Entries.TryGetValue(id, out e) && e.Hints != null && e.Hints.Length > 0;
    }

    /// <summary>
    /// Selects up to the requested number of distinct random clues for a body.
    /// </summary>
    /// <param name="id">The celestial body identifier.</param>
    /// <param name="count">The maximum number of clues to return.</param>
    /// <returns>Randomized clues without duplicates, or an empty array when the body has no clues.</returns>
    public static string[] PickHints(string id, int count)
    {
        Entry e;
        if (!Entries.TryGetValue(id, out e) || e.Hints == null || e.Hints.Length == 0) return new string[0];
        string[] available = e.Hints;
        if (Localization.Current != Localization.Language.Spanish &&
            LocalizedMissionContent.TryGet(id, out var translated))
            available = Localization.Current == Localization.Language.English ? translated.English : translated.Catalan;
        List<string> pool = new List<string>(available);
        List<string> picked = new List<string>();
        while (picked.Count < count && pool.Count > 0)
        {
            int i = Rng.Next(pool.Count);
            picked.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return picked.ToArray();
    }

    /// <summary>
    /// Selects a random fact for the specified body, using the generic fallback if none are available.
    /// </summary>
    public static string RandomFact(string id)
    {
        Entry e;
        if (!Entries.TryGetValue(id, out e) || e.Facts == null || e.Facts.Length == 0)
            return Localization.Text("Has completado el viaje hasta tu destino.", "You have reached your destination.",
                "Has completat el viatge fins a la teva destinació.");
        if (Localization.Current != Localization.Language.Spanish &&
            LocalizedMissionContent.TryGet(id, out var translated))
        {
            string[] facts = Localization.Current == Localization.Language.English ? translated.English : translated.Catalan;
            string name = GetName(id);
            return char.ToUpperInvariant(name[0]) + name.Substring(1) + " " + facts[Rng.Next(facts.Length)] + ".";
        }
        return e.Facts[Rng.Next(e.Facts.Length)];
    }

    /// <summary>Returns all educational facts for a discovered body in the selected language.</summary>
    public static string[] GetAlbumFacts(string id)
    {
        if (!Entries.TryGetValue(id, out Entry entry) || entry.Facts == null) return new string[0];
        if (Localization.Current == Localization.Language.Spanish || !LocalizedMissionContent.TryGet(id, out var translated))
            return (string[])entry.Facts.Clone();
        string[] source = Localization.Current == Localization.Language.English ? translated.English : translated.Catalan;
        string[] facts = new string[source.Length];
        string name = GetName(id);
        name = char.ToUpperInvariant(name[0]) + name.Substring(1);
        for (int i = 0; i < source.Length; i++) facts[i] = name + " " + source[i] + ".";
        return facts;
    }

    /// <summary>
    /// Selects a random fact from the dedicated Sun fact list.
    /// </summary>
    public static string RandomSunFact()
    {
        int index = Rng.Next(SunFacts.Length);
        switch (index)
        {
            case 0: return Localization.Text(SunFacts[index], "The Sun contains 99.86% of the solar system's mass.",
                "El Sol conté el 99,86 % de la massa del sistema solar.");
            case 1: return Localization.Text(SunFacts[index], "Sunlight takes about eight minutes and twenty seconds to reach Earth.",
                "La llum solar triga uns vuit minuts i vint segons a arribar a la Terra.");
            default: return Localization.Text(SunFacts[index], "The Sun's core exceeds fifteen million degrees.",
                "El nucli del Sol supera els quinze milions de graus.");
        }
    }

    /// <summary>
    /// Registers a body's display name, category, clues and facts under its identifier.
    /// </summary>
    static void Add(string id, string name, string kind, string[] hints, string[] facts)
    {
        Entries[id] = new Entry { Name = name, Kind = kind, Hints = hints, Facts = facts };
    }

    /// <summary>
    /// Populates the mission catalog with localized content for the supported celestial bodies.
    /// </summary>
    static MissionContent()
    {
        const string P = "el planeta", S = "el satélite", D = "el planeta enano";

        Add("Mercury", "Mercurio", P,
            new[] {
                "es el planeta más cercano al Sol",
                "es el más pequeño de todos los planetas del sistema solar",
                "no tiene lunas ni una atmósfera significativa",
                "completa su órbita alrededor del Sol en solo 88 días terrestres",
                "sufre cambios de temperatura enormes entre el día y la noche",
                "tarda unos 176 días terrestres en pasar de un amanecer al siguiente",
                "esconde hielo de agua en cráteres de sus polos que nunca reciben luz",
                "tiene una superficie llena de cráteres, muy parecida a la de la Luna",
                "lleva el nombre del mensajero de los dioses romanos",
                "tiene un gigantesco núcleo de hierro que ocupa gran parte de su interior" },
            new[] {
                "Un año mercuriano dura solo 88 días terrestres: es el año más corto de todos los planetas.",
                "Aunque es el más cercano al Sol, no es el más caliente: ese título es de Venus.",
                "Sus temperaturas van de unos 430 °C de día a unos -180 °C de noche.",
                "Su diámetro, de unos 4.880 km, es solo un 40 % mayor que el de la Luna.",
                "Entre un amanecer y el siguiente pasan unos 176 días terrestres.",
                "No tiene una atmósfera real, solo una exosfera extremadamente tenue.",
                "La sonda MESSENGER fue la primera en orbitarlo, en 2011.",
                "Su núcleo de hierro ocupa cerca del 85 % de su radio.",
                "En sus polos hay hielo de agua dentro de cráteres que nunca ven el Sol.",
                "La cuenca Caloris, de unos 1.550 km de ancho, es uno de los mayores impactos del sistema solar." });

        Add("Venus", "Venus", P,
            new[] {
                "es el planeta más caliente del sistema solar",
                "gira en sentido contrario al de la mayoría de los planetas",
                "tiene un día más largo que su año",
                "está cubierto por nubes de ácido sulfúrico",
                "tiene una atmósfera formada casi toda por dióxido de carbono",
                "se ve desde la Tierra como el brillante «lucero» del amanecer y del atardecer",
                "tiene casi el mismo tamaño que la Tierra",
                "soporta en su superficie una presión similar a la de 900 metros bajo el mar",
                "no tiene ninguna luna",
                "es el único planeta clásico con nombre de diosa, la del amor" },
            new[] {
                "Su superficie ronda los 465 °C, suficiente para fundir el plomo.",
                "Un día venusiano (243 días terrestres) dura más que su año (225 días).",
                "Gira al revés que la Tierra: allí el Sol saldría por el oeste.",
                "La presión en su superficie es unas 90 veces la de la Tierra.",
                "La sonda soviética Venera 7 fue la primera en transmitir desde su superficie, en 1970.",
                "Sus nubes reflejan tanta luz que es el astro más brillante del cielo nocturno después de la Luna.",
                "Tiene miles de volcanes y es posible que algunos sigan activos.",
                "Su diámetro es el 95 % del terrestre, por eso se le llama el «planeta gemelo».",
                "No tiene lunas ni anillos.",
                "Es el único planeta clásico que lleva nombre de diosa." });

        Add("Earth", "la Tierra", P,
            new string[0],
            new[] {
                "Es el único mundo conocido en el que hay vida.",
                "Cerca del 71 % de su superficie está cubierta por agua.",
                "Su atmósfera es aproximadamente un 78 % nitrógeno y un 21 % oxígeno.",
                "Tarda 365,25 días en orbitar el Sol, por eso existen los años bisiestos.",
                "La Luna estabiliza la inclinación de su eje y provoca las mareas.",
                "Su campo magnético desvía el viento solar y origina las auroras.",
                "Es el planeta más denso del sistema solar.",
                "Su eje, inclinado unos 23,4°, produce las estaciones.",
                "En el ecuador gira a unos 1.670 km/h.",
                "Tiene unos 4.540 millones de años." });

        Add("Moon", "la Luna", S,
            new[] {
                "es el único satélite natural de la Tierra",
                "siempre nos muestra la misma cara",
                "provoca las mareas de nuestros océanos",
                "fue pisado por seres humanos por primera vez en 1969",
                "probablemente se formó tras el choque de un cuerpo gigante contra la Tierra",
                "está cubierto de cráteres y de «mares» de lava solidificada",
                "tiene una gravedad de aproximadamente una sexta parte de la terrestre",
                "se aleja de la Tierra unos 3,8 centímetros cada año",
                "tarda unos 27 días en dar una vuelta completa a la Tierra",
                "es el quinto satélite más grande del sistema solar" },
            new[] {
                "Se aleja de la Tierra unos 3,8 cm cada año.",
                "Doce astronautas caminaron sobre su superficie entre 1969 y 1972.",
                "Su gravedad es el 16,5 % de la terrestre: allí pesarías unas seis veces menos.",
                "Siempre vemos la misma cara porque tarda lo mismo en rotar que en orbitar la Tierra.",
                "Tiene unos 4.500 millones de años y probablemente nació de un impacto gigante.",
                "Sus temperaturas oscilan entre unos 127 °C de día y -173 °C de noche.",
                "Hay hielo de agua en cráteres polares que permanecen siempre en sombra.",
                "Es el quinto satélite más grande del sistema solar.",
                "Su diámetro es algo más de una cuarta parte del de la Tierra.",
                "Los eclipses solares totales son posibles porque, desde la Tierra, la Luna parece casi del mismo tamaño que el Sol." });

        Add("Mars", "Marte", P,
            new[] {
                "se conoce como el planeta rojo",
                "debe su color al óxido de hierro de su superficie",
                "alberga el Monte Olimpo, el volcán más grande del sistema solar",
                "tiene dos pequeñas lunas llamadas Fobos y Deimos",
                "posee un cañón, Valles Marineris, de más de 4.000 km de longitud",
                "tiene casquetes polares de hielo de agua y de dióxido de carbono",
                "tiene un día casi igual de largo que el de la Tierra",
                "lleva el nombre del dios romano de la guerra",
                "es explorado por róveres como Curiosity y Perseverance",
                "tiene una atmósfera muy fina, formada sobre todo por dióxido de carbono" },
            new[] {
                "El Monte Olimpo mide unos 22 km de altura, casi tres veces el Everest.",
                "Un día marciano (un sol) dura 24 horas y 37 minutos.",
                "Valles Marineris se extiende más de 4.000 km, comparable a la anchura de Estados Unidos.",
                "Fobos y Deimos podrían ser asteroides capturados; Fobos se acerca poco a poco a Marte.",
                "Hace miles de millones de años tuvo ríos y lagos de agua líquida.",
                "Su gravedad es un 38 % de la terrestre.",
                "Las tormentas de polvo pueden llegar a cubrir el planeta entero.",
                "Su año dura 687 días terrestres.",
                "Su atmósfera es un 95 % dióxido de carbono y tiene menos del 1 % de la presión terrestre.",
                "El helicóptero Ingenuity logró en 2021 el primer vuelo propulsado en otro planeta." });

        Add("Jupiter", "Júpiter", P,
            new[] {
                "es el planeta más grande del sistema solar",
                "tiene una Gran Mancha Roja, una tormenta mayor que la Tierra",
                "es un gigante gaseoso formado sobre todo por hidrógeno y helio",
                "tiene más de noventa lunas, entre ellas Ío, Europa, Ganímedes y Calisto",
                "tiene el día más corto de todos los planetas: unas 10 horas",
                "posee un tenue sistema de anillos",
                "tiene el campo magnético más potente de los planetas",
                "lleva el nombre del rey de los dioses romanos",
                "es más masivo que todos los demás planetas juntos",
                "ha sido visitado por sondas como Pioneer, Voyager, Galileo y Juno" },
            new[] {
                "Su masa es unas 2,5 veces la de todos los demás planetas juntos.",
                "En su interior cabrían más de 1.300 Tierras.",
                "La Gran Mancha Roja se observa desde hace más de 150 años y se está encogiendo.",
                "Gira tan rápido que su día dura menos de 10 horas.",
                "Galileo descubrió sus cuatro lunas mayores en 1610.",
                "Sus bandas de nubes son corrientes de viento que soplan en sentidos alternos.",
                "No tiene superficie sólida: bajo las nubes el hidrógeno se vuelve líquido y luego metálico.",
                "Irradia más calor del que recibe del Sol.",
                "Tiene las auroras más intensas del sistema solar.",
                "En 1994 el cometa Shoemaker-Levy 9 se estrelló contra él." });

        Add("Saturn", "Saturno", P,
            new[] {
                "destaca por sus enormes anillos visibles",
                "es el segundo planeta más grande del sistema solar",
                "es menos denso que el agua",
                "tiene una luna, Titán, con una atmósfera densa",
                "tiene anillos formados sobre todo por hielo y fragmentos de roca",
                "tiene un huracán de forma hexagonal en su polo norte",
                "tiene una luna, Encélado, que expulsa chorros de agua helada",
                "lleva el nombre del dios romano de la agricultura",
                "fue orbitado durante trece años por la sonda Cassini",
                "se ve a simple vista desde la Tierra como un punto amarillento" },
            new[] {
                "Es menos denso que el agua: flotaría en un océano lo bastante grande.",
                "Sus anillos miden hasta 280.000 km de ancho, pero en muchos puntos solo unas decenas de metros de grosor.",
                "Cassini llegó en 2004 y terminó su misión en 2017 sumergiéndose en su atmósfera.",
                "En su polo norte hay una tormenta hexagonal de unos 30.000 km de ancho.",
                "Tiene más de 140 lunas conocidas.",
                "Sus vientos pueden superar los 1.800 km/h.",
                "Un año saturniano dura casi 29,5 años terrestres.",
                "Su día dura unas 10 horas y media.",
                "Los anillos podrían ser relativamente jóvenes, de unos cientos de millones de años.",
                "Galileo los vio en 1610 y los confundió con dos lunas a cada lado del planeta." });

        Add("Uranus", "Urano", P,
            new[] {
                "gira prácticamente tumbado sobre su eje",
                "es un gigante de hielo de color azul verdoso",
                "fue el primer planeta descubierto con telescopio, en 1781",
                "fue descubierto por William Herschel",
                "tiene lunas con nombres de personajes de Shakespeare y Pope",
                "tiene anillos estrechos y oscuros",
                "tiene la atmósfera más fría de todos los planetas, aunque no es el más lejano",
                "debe su color al metano de su atmósfera",
                "solo ha sido visitado por la Voyager 2, en 1986",
                "tarda 84 años terrestres en dar una vuelta al Sol" },
            new[] {
                "Su eje está inclinado unos 98°, así que rueda de lado por su órbita.",
                "Herschel lo descubrió en 1781 y quiso llamarlo «Georgium Sidus» en honor al rey Jorge III.",
                "Su atmósfera ha llegado a unos -224 °C, la más fría registrada en un planeta.",
                "Cada polo pasa unos 42 años seguidos a la luz del Sol y otros 42 en oscuridad.",
                "El metano de su atmósfera le da el tono azul verdoso.",
                "Tiene 13 anillos conocidos y unas 28 lunas.",
                "Solo la Voyager 2 lo ha sobrevolado, en enero de 1986.",
                "Su diámetro es unas cuatro veces el de la Tierra.",
                "Su rotación es retrógrada, como la de Venus.",
                "Su día dura unas 17 horas." });

        Add("Neptune", "Neptuno", P,
            new[] {
                "es el planeta más lejano del Sol",
                "tiene los vientos más rápidos del sistema solar",
                "fue localizado gracias a cálculos matemáticos antes de verlo con un telescopio",
                "es un gigante de hielo de un azul intenso",
                "tiene una gran luna, Tritón, que orbita en sentido contrario a su rotación",
                "fue descubierto en 1846",
                "solo ha sido visitado por la Voyager 2, en 1989",
                "tardó unos 165 años en completar su primera órbita desde que se descubrió",
                "tuvo una Gran Mancha Oscura que apareció y desapareció",
                "lleva el nombre del dios romano del mar" },
            new[] {
                "Se descubrió en 1846 gracias a los cálculos de Le Verrier y Adams.",
                "Sus vientos alcanzan unos 2.000 km/h, los más veloces conocidos del sistema solar.",
                "Un año neptuniano dura unos 165 años terrestres.",
                "Completó su primera órbita desde el descubrimiento en 2011.",
                "La Voyager 2 lo sobrevoló en agosto de 1989.",
                "Tiene 16 lunas conocidas; la mayor es Tritón.",
                "Su color azul se debe al metano y a otro compuesto aún no identificado.",
                "Irradia unas 2,6 veces más energía de la que recibe del Sol.",
                "Está a unos 4.500 millones de km del Sol, 30 veces la distancia de la Tierra.",
                "Tiene un sistema de anillos tenues con arcos más brillantes." });

        Add("Io", "Ío", S,
            new[] {
                "es el cuerpo con más actividad volcánica del sistema solar",
                "es una luna de Júpiter",
                "tiene colores amarillos y anaranjados por el azufre",
                "es una de las cuatro lunas galileanas",
                "se calienta por dentro con las mareas que provoca Júpiter",
                "tiene volcanes que lanzan columnas de gas a cientos de kilómetros",
                "es la más cercana a Júpiter de las lunas galileanas",
                "casi no tiene cráteres porque su superficie se renueva constantemente",
                "es algo mayor que nuestra Luna",
                "recibe el nombre de una sacerdotisa amada por Zeus" },
            new[] {
                "Tiene más de 400 volcanes activos.",
                "Sus erupciones pueden lanzar material a más de 300 km de altura.",
                "Las mareas de Júpiter y de otras lunas flexionan su interior y lo calientan.",
                "Su superficie se renueva tan deprisa que apenas conserva cráteres.",
                "Da una vuelta a Júpiter en solo 1,77 días.",
                "Su diámetro, de 3.643 km, es algo mayor que el de la Luna.",
                "Galileo la descubrió en 1610 junto con Europa, Ganímedes y Calisto.",
                "Sus colores se deben al azufre y a sus compuestos.",
                "Mantiene una resonancia orbital 4:2:1 con Europa y Ganímedes.",
                "Tiene una atmósfera finísima de dióxido de azufre." });

        Add("Europa", "Europa", S,
            new[] {
                "oculta un océano de agua líquida bajo su corteza de hielo",
                "es una luna de Júpiter",
                "es uno de los mejores candidatos del sistema solar para albergar vida",
                "tiene una superficie de hielo surcada por grietas rojizas",
                "es la más pequeña de las cuatro lunas galileanas",
                "podría tener más agua líquida que todos los océanos de la Tierra juntos",
                "tiene una de las superficies más lisas del sistema solar",
                "espera la visita de la misión Europa Clipper",
                "podría expulsar chorros de vapor de agua",
                "recibe el nombre de una princesa fenicia raptada por Zeus" },
            new[] {
                "Se estima que su océano subterráneo contiene aproximadamente el doble de agua que los océanos de la Tierra.",
                "Su corteza de hielo tendría entre 15 y 25 km de grosor.",
                "Es la sexta luna más grande del sistema solar.",
                "La misión Europa Clipper se lanzó en octubre de 2024 y llegará en 2030.",
                "Tiene muy pocos cráteres, lo que indica una superficie geológicamente joven.",
                "Las líneas rojizas son grietas con sales y otros compuestos.",
                "El telescopio Hubble observó posibles chorros de vapor de agua.",
                "Da una vuelta a Júpiter cada 3,5 días.",
                "Su diámetro, de 3.122 km, es algo menor que el de la Luna.",
                "Tiene una atmósfera de oxígeno extremadamente tenue." });

        Add("Ganymede", "Ganímedes", S,
            new[] {
                "es el satélite más grande del sistema solar",
                "es mayor que el planeta Mercurio",
                "es la única luna conocida con campo magnético propio",
                "es una luna de Júpiter",
                "podría ocultar un océano de agua salada entre capas de hielo",
                "combina zonas oscuras y antiguas con zonas claras y surcadas",
                "fue sobrevolado por la sonda Juno en 2021",
                "tarda unos 7 días en orbitar su planeta",
                "espera la visita de la misión JUICE de la ESA",
                "lleva el nombre del joven copero de los dioses" },
            new[] {
                "Su diámetro, de 5.268 km, supera al de Mercurio, aunque tiene menos masa.",
                "Es la única luna del sistema solar con campo magnético propio.",
                "Se cree que bajo su superficie hay un océano salado con más agua que todos los de la Tierra.",
                "Tiene auroras alrededor de sus polos.",
                "Mantiene una resonancia orbital con Ío y Europa.",
                "La misión JUICE de la ESA lo orbitará a partir de 2034.",
                "Es el noveno objeto más grande del sistema solar, contando el Sol.",
                "Su superficie mezcla terreno oscuro lleno de cráteres con terreno claro y surcado.",
                "Galileo lo descubrió en 1610.",
                "Se cree que tiene un núcleo de hierro líquido que genera su campo magnético." });

        Add("Callisto", "Calisto", S,
            new[] {
                "es la más alejada de Júpiter de las cuatro lunas galileanas",
                "tiene una de las superficies con más cráteres del sistema solar",
                "tiene una superficie muy antigua, de unos 4.000 millones de años",
                "es el tercer satélite más grande del sistema solar",
                "apenas tiene actividad geológica y está lejos de la radiación de Júpiter",
                "podría ocultar un océano subterráneo",
                "tiene una enorme estructura, Valhalla, con anillos concéntricos",
                "se ha propuesto como lugar para una futura base humana",
                "es una luna de Júpiter",
                "tarda casi 17 días en dar una vuelta a su planeta" },
            new[] {
                "Es la tercera luna más grande del sistema solar, con 4.821 km de diámetro.",
                "Su superficie tiene unos 4.000 millones de años y es de las más craterizadas.",
                "La estructura Valhalla tiene anillos que se extienden unos 3.800 km.",
                "Orbita fuera del cinturón de radiación más intenso de Júpiter.",
                "Su interior es una mezcla poco diferenciada de hielo y roca.",
                "Los datos de la sonda Galileo sugieren un posible océano subterráneo.",
                "Siempre muestra la misma cara a Júpiter.",
                "Tiene una atmósfera finísima de dióxido de carbono.",
                "Se ha propuesto como lugar para una futura base tripulada.",
                "Da una vuelta a Júpiter cada 16,7 días." });

        Add("Enceladus", "Encélado", S,
            new[] {
                "expulsa chorros de agua helada desde su polo sur",
                "es una luna de Saturno",
                "es muy pequeña: mide unos 500 km de diámetro",
                "es uno de los cuerpos más brillantes del sistema solar",
                "oculta un océano de agua salada bajo el hielo",
                "alimenta uno de los anillos de Saturno",
                "fue estudiada por la sonda Cassini, que descubrió sus géiseres",
                "tiene fracturas llamadas «rayas de tigre» en su polo sur",
                "es uno de los lugares más prometedores para buscar vida",
                "recibe el nombre de un gigante de la mitología griega" },
            new[] {
                "Su superficie refleja casi toda la luz que recibe, como nieve recién caída.",
                "Sus géiseres alimentan el anillo E de Saturno.",
                "Cassini detectó en sus chorros agua, sales, moléculas orgánicas e hidrógeno.",
                "Mide solo 504 km de diámetro: cabría dentro de la península ibérica.",
                "Su océano está bajo una corteza de hielo que en el polo sur es muy fina.",
                "William Herschel la descubrió en 1789.",
                "Da una vuelta a Saturno en 1,37 días.",
                "Las «rayas de tigre» son fracturas por las que escapa el vapor de agua.",
                "Combina regiones con cráteres antiguos y otras de hielo joven y liso.",
                "Las mareas de Saturno mantienen caliente su interior." });

        Add("Titan", "Titán", S,
            new[] {
                "es la mayor luna de Saturno",
                "tiene una atmósfera más densa que la de la Tierra",
                "es la única luna del sistema solar con una atmósfera espesa",
                "tiene lagos y mares de metano y etano líquidos",
                "recibió en 2005 la visita de la sonda Huygens, que aterrizó en su superficie",
                "tiene una atmósfera formada sobre todo por nitrógeno",
                "es mayor que el planeta Mercurio",
                "tiene un cielo anaranjado que oculta su superficie a simple vista",
                "recibirá la visita del dron Dragonfly de la NASA",
                "tiene un ciclo de lluvias, pero de metano" },
            new[] {
                "Es la segunda luna más grande del sistema solar, con 5.150 km de diámetro.",
                "La presión en su superficie es 1,5 veces la terrestre.",
                "La sonda Huygens aterrizó el 14 de enero de 2005, el aterrizaje más lejano realizado hasta hoy.",
                "Tiene ríos, lagos y mares de metano y etano líquidos.",
                "Es el único cuerpo, además de la Tierra, con líquidos estables en su superficie.",
                "Su atmósfera es un 95 % nitrógeno.",
                "Bajo su superficie podría haber un océano de agua y amoníaco.",
                "El dron nuclear Dragonfly de la NASA despegará en 2028 y llegará en 2034.",
                "Con tan poca gravedad y tanta atmósfera, en teoría un humano podría volar con alas atadas a los brazos.",
                "Su temperatura en la superficie es de unos -179 °C." });

        Add("Triton", "Tritón", S,
            new[] {
                "es la mayor luna de Neptuno",
                "orbita en sentido contrario al de giro de su planeta",
                "probablemente es un objeto capturado del cinturón de Kuiper",
                "tiene géiseres de nitrógeno",
                "es uno de los lugares más fríos del sistema solar",
                "se acerca poco a poco a su planeta y acabará despedazado",
                "tiene una superficie rosada con textura de piel de melón",
                "fue visitado por la Voyager 2 en 1989",
                "fue descubierto solo 17 días después de su planeta",
                "recibe el nombre de un hijo del dios del mar" },
            new[] {
                "Su órbita retrógrada indica que nació fuera del sistema de Neptuno.",
                "Su temperatura en la superficie es de unos -235 °C.",
                "La Voyager 2 vio géiseres de nitrógeno que lanzaban material a unos 8 km de altura.",
                "William Lassell lo descubrió el 10 de octubre de 1846, 17 días después de Neptuno.",
                "Dentro de unos 3.600 millones de años podría romperse y formar un anillo.",
                "Su diámetro es de 2.707 km.",
                "Es la única luna grande del sistema solar con órbita retrógrada.",
                "Tiene una atmósfera tenue de nitrógeno.",
                "Los casquetes de nitrógeno helado le dan tonos rosados.",
                "Su terreno de «piel de melón» no se conoce en ningún otro cuerpo." });

        Add("Ceres", "Ceres", D,
            new[] {
                "es el único planeta enano del cinturón de asteroides",
                "es el objeto más grande del cinturón de asteroides",
                "fue el primer asteroide descubierto, en 1801",
                "fue descubierto por el astrónomo italiano Giuseppe Piazzi",
                "fue orbitado por la sonda Dawn",
                "tiene brillantes manchas de sales en el cráter Occator",
                "recibe el nombre de la diosa romana de la agricultura",
                "esconde mucha agua helada bajo su superficie",
                "se sitúa entre las órbitas de Marte y Júpiter",
                "mide unos 940 km de diámetro" },
            new[] {
                "Contiene cerca de un tercio de la masa total del cinturón de asteroides.",
                "Piazzi lo descubrió el 1 de enero de 1801.",
                "La sonda Dawn llegó en 2015 y fue la primera en orbitar un planeta enano.",
                "Las manchas brillantes del cráter Occator son depósitos de carbonato de sodio.",
                "Bajo su superficie hay agua helada y posiblemente salmuera líquida.",
                "Se clasificó como planeta enano en 2006.",
                "Tiene un volcán de hielo, Ahuna Mons, de unos 4 km de altura.",
                "Su año dura 4,6 años terrestres.",
                "Su gravedad es solo el 3 % de la terrestre.",
                "De su nombre derivan la palabra «cereal» y el elemento químico cerio." });

        Add("Eris", "Eris", D,
            new[] {
                "es el planeta enano más masivo que se conoce",
                "con su descubrimiento llevó a que Plutón dejara de ser considerado planeta",
                "tiene una luna llamada Disnomia",
                "fue descubierto en 2005",
                "tiene una órbita muy alargada e inclinada",
                "pertenece al disco disperso, mucho más allá de Neptuno",
                "refleja casi toda la luz que recibe del Sol",
                "recibe el nombre de la diosa griega de la discordia",
                "orbita mucho más lejos que Neptuno y apenas recibe luz del Sol",
                "tarda unos 559 años en dar una vuelta al Sol" },
            new[] {
                "Es un 27 % más masivo que Plutón, aunque de diámetro casi igual.",
                "Su descubrimiento llevó a la Unión Astronómica Internacional a definir «planeta enano» en 2006.",
                "Tarda unos 559 años en orbitar el Sol.",
                "Su luna Disnomia lleva el nombre de la hija de la diosa Eris.",
                "Su órbita está inclinada unos 44° respecto al plano de los planetas.",
                "Su superficie de hielo de metano refleja casi toda la luz solar.",
                "Antes de su nombre oficial se la apodó «Xena».",
                "Su distancia al Sol varía entre unas 38 y 98 UA.",
                "Su diámetro, de unos 2.326 km, es ligeramente menor que el de Plutón.",
                "Su temperatura media es de unos -240 °C." });

        Add("Haumea", "Haumea", D,
            new[] {
                "tiene forma de balón de rugby",
                "gira sobre sí mismo en menos de cuatro horas",
                "tiene dos lunas llamadas Hi'iaka y Namaka",
                "tiene un anillo, descubierto en 2017",
                "pertenece al cinturón de Kuiper",
                "recibe el nombre de la diosa hawaiana de la fertilidad y el parto",
                "tiene una superficie cubierta de hielo de agua casi puro",
                "fue descubierto a comienzos de los años 2000",
                "es uno de los objetos grandes que giran más rápido del sistema solar",
                "debe su forma y sus lunas, probablemente, a una colisión antigua" },
            new[] {
                "Gira una vez cada 3,9 horas, la rotación más rápida entre los objetos grandes conocidos.",
                "Su forma de elipsoide alcanza casi 2.300 km en su eje mayor.",
                "Su anillo se descubrió en 2017 observando una ocultación de una estrella.",
                "Sus lunas, Hi'iaka y Namaka, se llaman como dos hijas de la diosa.",
                "Su nombre es el de la diosa hawaiana del parto.",
                "Tarda unos 284 años en orbitar el Sol.",
                "Su superficie es de hielo de agua casi puro.",
                "Existe una familia de fragmentos helados con su misma composición, fruto de una colisión.",
                "Fue reconocido como planeta enano en 2008.",
                "Se encuentra de media a unas 43 UA del Sol." });

        Add("Makemake", "Makemake", D,
            new[] {
                "es uno de los planetas enanos más grandes del cinturón de Kuiper",
                "recibe el nombre del dios creador del pueblo rapa nui de la isla de Pascua",
                "fue descubierto en 2005, cerca de la Pascua",
                "tiene una pequeña luna descubierta en 2016",
                "tiene un color rojizo",
                "tiene una superficie cubierta de hielo de metano",
                "es uno de los objetos más brillantes del cinturón de Kuiper, tras Plutón",
                "tarda unos 306 años en dar una vuelta al Sol",
                "fue reconocido como planeta enano en 2008",
                "fue apodado al principio «Conejo de Pascua»" },
            new[] {
                "Se descubrió el 31 de marzo de 2005, pocos días antes de la Pascua, y se le apodó «Conejo de Pascua».",
                "Su nombre viene del dios creador de la mitología rapa nui.",
                "Su diámetro, de unos 1.430 km, es aproximadamente dos tercios del de Plutón.",
                "Su pequeña luna se descubrió en 2016 con el telescopio Hubble.",
                "Su superficie, de metano, etano y nitrógeno helados, es de color rojizo.",
                "Tarda unos 306 años en orbitar el Sol.",
                "Está a unas 45 UA del Sol.",
                "Su temperatura ronda los -240 °C.",
                "Fue reconocido como planeta enano en 2008.",
                "Su día dura unas 22,8 horas." });

        Add("Phobos", "Fobos", S,
            new[] {
                "es la luna más grande de Marte",
                "orbita más cerca de Marte que Deimos",
                "fue descubierto por Asaph Hall en agosto de 1877, después de su compañero",
                "tiene un cráter llamado Stickney",
                "da una vuelta a Marte en menos de ocho horas",
                "se acerca lentamente a Marte",
                "tiene surcos largos en su superficie irregular",
                "mide unos 22 km de diámetro medio",
                "recibe su nombre del miedo en la mitología griega",
                "puede aparecer por el oeste desde Marte" },
            new[] {
                "Su cráter Stickney mide unos 9 km y ocupa gran parte del cuerpo.",
                "Su diámetro medio ronda los 22 km.",
                "Completa una órbita en unas 7 horas y 39 minutos.",
                "Su distancia media al centro marciano es de unos 9.375 km.",
                "Asaph Hall lo descubrió en 1877.",
                "Su nombre alude al miedo, compañero de Ares en la mitología.",
                "Muestra casi siempre la misma cara a Marte.",
                "Las mareas hacen que su órbita se acerque lentamente al planeta.",
                "Podría romperse en el futuro y formar un anillo alrededor de Marte.",
                "Su origen todavía se investiga." });

        Add("Deimos", "Deimos", S,
            new[] {
                "es la luna menor de Marte",
                "orbita más lejos de Marte que Fobos",
                "fue la primera de las dos lunas marcianas descubiertas por Asaph Hall",
                "tiene un diámetro medio de unos 12 km",
                "tarda poco más de treinta horas en orbitar Marte",
                "posee una superficie más suave que Fobos",
                "tiene cráteres bautizados Swift y Voltaire",
                "recibe el nombre de la personificación griega del terror",
                "se encuentra a unos 23.457 km del centro marciano",
                "es el satélite exterior del planeta rojo" },
            new[] {
                "Asaph Hall lo descubrió en agosto de 1877.",
                "Su diámetro medio es de unos 12 km.",
                "Completa una vuelta en 1,26 días terrestres.",
                "Está a unos 23.457 km del centro de Marte.",
                "Su polvo superficial rellena parcialmente muchos cráteres.",
                "Swift y Voltaire dan nombre a dos cráteres por sus escritos sobre lunas marcianas.",
                "El cráter mayor tiene unos 2,3 km.",
                "Su gravedad superficial es extremadamente baja.",
                "La luna presenta casi siempre la misma cara a Marte.",
                "Es uno de los dos objetos naturales que orbitan el planeta rojo." });

        Add("Metis", "Metis", S,
            new[] {
                "tiene la órbita más interna de las lunas de Júpiter",
                "completa una vuelta en unas siete horas",
                "mide alrededor de 43 km de diámetro medio",
                "orbita a unos 128.000 km del centro de Júpiter",
                "contribuye al polvo del anillo principal joviano junto a Adrastea",
                "es mayor que su vecina Adrastea",
                "fue identificado en imágenes de Voyager 1 en 1979",
                "lleva el nombre de la primera esposa de Zeus",
                "se mueve alrededor de Júpiter más rápido de lo que gira el planeta",
                "es el satélite joviano regular que tarda menos en completar su órbita" },
            new[] {
                "Su órbita está a unos 128.000 km del centro de Júpiter.",
                "Su periodo orbital es de unas 7,1 horas.",
                "El diámetro medio estimado es de 43 km.",
                "Se identificó en fotografías tomadas por Voyager 1.",
                "Su designación romana es Júpiter XVI.",
                "Su material contribuye al anillo principal del planeta.",
                "La luna tiene una forma irregular.",
                "Su vecina Adrastea recorre una órbita ligeramente más externa.",
                "Su nombre procede de la mitología griega.",
                "El satélite gira alrededor de Júpiter en menos tiempo que el día joviano." });

        Add("Adrastea", "Adrastea", S,
            new[] {
                "es la menor de las cuatro lunas internas de Júpiter",
                "orbita inmediatamente más allá de Metis",
                "mide unos 16 km de diámetro medio",
                "se sitúa en el borde exterior del anillo principal de Júpiter",
                "tarda unas 7,16 horas en completar su órbita",
                "fue descubierta mediante imágenes de Voyager 2 en 1979",
                "recibe el nombre de una ninfa vinculada a la infancia de Zeus",
                "está a unos 129.000 km del centro joviano",
                "es la segunda luna más cercana al centro de Júpiter",
                "tiene la designación Júpiter XV" },
            new[] {
                "Su diámetro medio estimado es de unos 16 km.",
                "Se descubrió en 1979 con Voyager 2.",
                "La órbita tiene un periodo de aproximadamente 7,16 horas.",
                "Se encuentra a unos 129.000 km del centro joviano.",
                "Su polvo ayuda a mantener el anillo principal de Júpiter.",
                "Es menor que Metis, Amaltea y Tebe.",
                "La gravedad de este cuerpo irregular es muy pequeña.",
                "La designación Júpiter XV corresponde a esta luna.",
                "Su nombre recuerda a una figura que cuidó de Zeus.",
                "Completa la vuelta al planeta en menos de un día joviano." });

        Add("Amalthea", "Amaltea", S,
            new[] {
                "es la mayor de las cuatro lunas internas de Júpiter",
                "fue descubierta por Edward Emerson Barnard en 1892",
                "es una luna joviana de color rojizo",
                "tiene un diámetro medio de unos 167 km",
                "orbita a unos 181.400 km del centro de Júpiter",
                "completa una órbita en unas doce horas",
                "da nombre a uno de los anillos difusos de Júpiter",
                "lleva el nombre de la nodriza de Zeus",
                "tiene una densidad cercana a la del agua",
                "fue la quinta luna de Júpiter descubierta" },
            new[] {
                "Barnard descubrió esta luna con un telescopio terrestre en 1892.",
                "Mide unos 167 km de diámetro medio.",
                "Sus dimensiones son desiguales y su forma alargada.",
                "Completa una órbita aproximadamente cada doce horas.",
                "El polvo expulsado de su superficie alimenta un anillo difuso.",
                "Su color rojizo podría estar relacionado con materiales procedentes de Ío.",
                "Su densidad media es cercana a 1 gramo por centímetro cúbico.",
                "La órbita mide alrededor de 181.400 km desde el centro joviano.",
                "Galileo pasó cerca de Amaltea en 2002.",
                "En la tradición mítica Amaltea alimentó al pequeño Zeus." });

        Add("Thebe", "Tebe", S,
            new[] {
                "es la más externa de las cuatro lunas interiores de Júpiter",
                "mide unos 99 km de diámetro medio",
                "orbita entre Amaltea e Ío",
                "se encuentra a unos 221.900 km del centro joviano",
                "tarda unas dieciséis horas en orbitar Júpiter",
                "fue identificada a partir de imágenes de Voyager 1 en 1979",
                "da nombre al anillo difuso joviano más externo de los dos asociados a Amaltea y Tebe",
                "presenta el cráter Zethus",
                "tiene la designación Júpiter XIV",
                "es la segunda luna de mayor tamaño entre las cuatro internas de Júpiter" },
            new[] {
                "Su diámetro medio es de aproximadamente 99 km.",
                "Su periodo orbital ronda las 16,2 horas.",
                "Está a unos 221.900 km del centro joviano.",
                "Su forma es irregular.",
                "El cráter Zethus es uno de sus rasgos destacados.",
                "Los impactos liberan polvo que contribuye al anillo asociado a Tebe.",
                "Se descubrió gracias a imágenes de Voyager 1.",
                "Júpiter XIV es su designación romana.",
                "Su órbita está por dentro de la de Ío.",
                "Es menor que Amaltea, pero supera a Metis y Adrastea en tamaño." });

        Add("Mimas", "Mimas", S,
            new[] {
                "tiene un enorme cráter llamado Herschel",
                "recuerda a una estación espacial esférica de la ciencia ficción",
                "es una luna helada de Saturno de unos 396 km",
                "fue descubierto por William Herschel en 1789",
                "orbita Saturno en menos de un día terrestre",
                "influye mediante resonancia en la división de Cassini",
                "orbita más cerca de Saturno que Encélado",
                "tiene un cráter de alrededor de 130 km de ancho",
                "se encuentra a unos 186.000 km del centro de Saturno",
                "recibe el nombre de un gigante de la mitología griega" },
            new[] {
                "Herschel es un cráter de unos 130 km de diámetro.",
                "El cuerpo mide cerca de 396 km de diámetro.",
                "William Herschel lo observó en 1789.",
                "Su órbita dura unas 22,6 horas.",
                "Su distancia media al centro de Saturno es de 186.000 km.",
                "La resonancia orbital con partículas del anillo influye en la división de Cassini.",
                "Su densidad sugiere una composición rica en hielo.",
                "El cráter Herschel le da una apariencia muy característica.",
                "Los estudios del movimiento de Mimas sugieren un océano interno joven.",
                "Mantiene aproximadamente la misma cara orientada hacia Saturno." });

        Add("Tethys", "Tetis", S,
            new[] {
                "tiene un inmenso cráter llamado Odiseo",
                "tiene un cañón llamado Ithaca Chasma",
                "orbita Saturno a unos 295.000 km de su centro",
                "mide unos 1.062 km de diámetro",
                "fue descubierta por Giovanni Domenico Cassini en 1684",
                "completa una vuelta a Saturno en menos de dos días terrestres",
                "tiene dos pequeños compañeros orbitales llamados Telesto y Calipso",
                "está compuesta principalmente por hielo de agua",
                "recibe el nombre de la esposa mitológica de Océano",
                "orbita entre Encélado y Dione" },
            new[] {
                "Odiseo mide alrededor de 400 km de ancho.",
                "Ithaca Chasma se extiende por gran parte de su superficie.",
                "Su diámetro medio ronda los 1.062 km.",
                "Cassini descubrió Tetis en 1684.",
                "Su año dura aproximadamente 1,89 días terrestres.",
                "Su órbita se sitúa a unos 295.000 km del centro de Saturno.",
                "Su baja densidad es compatible con abundante hielo.",
                "Telesto y Calipso comparten su región orbital en puntos troyanos.",
                "Su nombre procede de una titánide de la mitología griega.",
                "Su superficie es muy reflectante." });

        Add("Miranda", "Miranda", S,
            new[] {
                "es la menor de las cinco grandes lunas de Urano",
                "es la más interna de las cinco grandes lunas de Urano",
                "fue descubierta por Gerard Kuiper en 1948",
                "posee el impresionante acantilado Verona Rupes",
                "tiene tres regiones geológicas conocidas como coronas",
                "mide unos 472 km de diámetro",
                "completa una órbita en cerca de 1,4 días",
                "lleva el nombre de la hija de Próspero en una obra de Shakespeare",
                "fue fotografiada de cerca por Voyager 2 en 1986",
                "orbita a unos 129.846 km del centro de Urano" },
            new[] {
                "Gerard Kuiper la descubrió en 1948.",
                "Su diámetro medio es de unos 472 km.",
                "Verona Rupes es un enorme escarpe.",
                "Voyager 2 obtuvo imágenes cercanas en 1986.",
                "Su terreno presenta regiones de edades y texturas muy diferentes.",
                "Su periodo orbital ronda los 1,41 días terrestres.",
                "Las coronas son grandes conjuntos de crestas y valles.",
                "Se cree que contiene hielo de agua y roca.",
                "Su nombre viene de La tempestad, de Shakespeare.",
                "Se encuentra a unos 129.846 km del centro de Urano." });

        Add("Ariel", "Ariel", S,
            new[] {
                "es la más brillante de las grandes lunas de Urano",
                "fue descubierta por William Lassell en 1851 junto a Umbriel",
                "orbita entre Miranda y Umbriel",
                "mide unos 1.158 km de diámetro",
                "tarda unos dos días y medio en dar una vuelta a Urano",
                "tiene una superficie surcada por valles interconectados",
                "recibe el nombre de un espíritu literario asociado a La tempestad",
                "orbita a unos 190.929 km del centro de Urano",
                "tiene menos grandes cráteres que Umbriel",
                "es ligeramente menor que Umbriel pero bastante más reflectante" },
            new[] {
                "William Lassell observó Ariel en 1851.",
                "Su diámetro es de unos 1.158 km.",
                "Su periodo orbital es de 2,52 días.",
                "Tiene valles y llanuras que indican una historia geológica compleja.",
                "Su superficie refleja más luz que las otras grandes lunas de Urano.",
                "La sonda Voyager 2 fotografió parte de su superficie en 1986.",
                "Su densidad sugiere una mezcla de roca y hielo.",
                "El nombre también aparece en La tempestad de Shakespeare.",
                "Orbita a unos 191.000 km del centro de Urano.",
                "Las regiones menos craterizadas podrían ser geológicamente más jóvenes." });

        Add("Umbriel", "Umbriel", S,
            new[] {
                "es la más oscura de las cinco grandes lunas de Urano",
                "tiene un cráter con un anillo brillante llamado Wunda",
                "fue descubierta en 1851 por William Lassell junto a Ariel",
                "orbita entre Ariel y Titania",
                "mide unos 1.169 km de diámetro",
                "tarda algo más de cuatro días en completar su órbita",
                "se encuentra a unos 266.000 km del centro de Urano",
                "está muy cubierta de cráteres antiguos",
                "lleva el nombre de un personaje de Alexander Pope",
                "es ligeramente mayor que Ariel pero mucho menos brillante" },
            new[] {
                "Wunda destaca por su depósito circular de material brillante.",
                "Su diámetro medio ronda los 1.169 km.",
                "Lassell lo descubrió en 1851.",
                "Completa su órbita en 4,14 días.",
                "Se sitúa a unos 266.000 km del centro de Urano.",
                "El nombre proviene del poema El rizo robado, de Alexander Pope.",
                "Su relieve conserva numerosos cráteres de impacto.",
                "Es la más oscura de las cinco grandes lunas uranianas.",
                "Probablemente contiene roca y hielo de agua.",
                "Voyager 2 la observó en 1986." });

        Add("Titania", "Titania", S,
            new[] {
                "es la luna más grande de Urano",
                "fue descubierta por William Herschel en 1787 junto a Oberón",
                "mide unos 1.578 km de diámetro",
                "lleva el nombre de la reina de las hadas de Shakespeare",
                "posee el gran sistema de cañones Messina Chasmata",
                "tarda cerca de 8,7 días en orbitar Urano",
                "se encuentra a unos 436.298 km del centro de Urano",
                "orbita por fuera de Umbriel y por dentro de Oberón",
                "es mayor que Oberón pero orbita más cerca del planeta",
                "muestra largas fracturas que recorren su superficie helada" },
            new[] {
                "Es la mayor de las lunas de Urano, con unos 1.578 km de diámetro.",
                "Herschel descubrió Titania en 1787.",
                "Su órbita dura cerca de 8,71 días.",
                "Se encuentra a unos 436.300 km del centro de Urano.",
                "Las extensas fracturas indican cambios de volumen en el pasado.",
                "Su nombre recuerda a la reina de las hadas de El sueño de una noche de verano.",
                "Combina hielo y material rocoso.",
                "Voyager 2 obtuvo imágenes de su superficie en 1986.",
                "Messina Chasmata es uno de sus grandes sistemas de fracturas.",
                "Tiene un diámetro similar al de Rea, aunque Titania es ligeramente mayor." });

        Add("Oberon", "Oberón", S,
            new[] {
                "es la más exterior de las cinco grandes lunas de Urano",
                "es la segunda luna de mayor tamaño de Urano",
                "fue descubierta por William Herschel en 1787 junto a Titania",
                "mide unos 1.523 km de diámetro",
                "tarda unos 13,5 días en orbitar Urano",
                "tiene cráteres con nombres como Hamlet y Macbeth",
                "lleva el nombre del rey de las hadas en Shakespeare",
                "presenta material oscuro en algunos fondos de cráteres",
                "orbita a unos 583.500 km del centro de Urano",
                "es menor que Titania y está más alejada del planeta" },
            new[] {
                "Herschel descubrió Oberón en 1787.",
                "El diámetro medio es de unos 1.523 km.",
                "Es la segunda luna más grande de Urano.",
                "Se encuentra a unos 583.500 km del centro del planeta.",
                "Su periodo orbital ronda los 13,46 días.",
                "Su nombre procede de El sueño de una noche de verano.",
                "Se aprecian terrenos antiguos y muy craterizados.",
                "Voyager 2 fotografió su superficie en 1986.",
                "Uno de sus cráteres lleva el nombre de Hamlet.",
                "Los depósitos oscuros de algunos impactos son un rasgo característico." });

        Add("Proteus", "Proteo", S,
            new[] {
                "es la segunda luna de mayor tamaño de Neptuno, tras Tritón",
                "fue descubierta en 1989 gracias a Voyager 2",
                "es una luna oscura e irregular de unos 416 km",
                "se encuentra a unos 117.700 km del centro de Neptuno",
                "completa una órbita en aproximadamente 27 horas",
                "posee un gran cráter llamado Pharos",
                "recibe el nombre de una divinidad marina capaz de cambiar de forma",
                "orbita más cerca de Neptuno que Tritón",
                "es mayor que Nereida",
                "tiene la designación Neptuno VIII" },
            new[] {
                "Voyager 2 descubrió Proteo en 1989.",
                "Su diámetro medio ronda los 416 km.",
                "Su forma no es completamente esférica pese a su tamaño.",
                "Completa una vuelta en unos 1,12 días terrestres.",
                "Su órbita se sitúa a 117.700 km del centro de Neptuno.",
                "Pharos es una de sus mayores estructuras de impacto.",
                "Refleja poca luz, lo que dificultó su descubrimiento desde la Tierra.",
                "El nombre corresponde a una figura marina de la mitología griega.",
                "Es la mayor luna interior de Neptuno.",
                "Es la segunda luna más grande de Neptuno después de Tritón." });

        Add("Dysnomia", "Disnomia", S,
            new[] {
                "es la única luna conocida de Eris",
                "fue descubierta en 2005 junto al estudio del planeta enano Eris",
                "tarda unos 15,8 días en orbitar Eris",
                "tiene un diámetro estimado cercano a 700 km",
                "es mucho menos brillante que su planeta enano",
                "lleva el nombre de una hija mitológica de Eris vinculada a la ilegalidad",
                "permitió estimar la masa de Eris",
                "se encuentra a unos 37.350 km del centro de Eris",
                "fue observada desde el observatorio Keck",
                "es la luna de un planeta enano más masivo que Plutón" },
            new[] {
                "Se descubrió mediante observaciones de Keck en 2005.",
                "Su diámetro se estima en unos 700 km, con incertidumbre considerable.",
                "Su periodo orbital es de aproximadamente 15,79 días.",
                "Su separación media de Eris ronda los 37.350 km.",
                "La órbita permitió determinar la masa de Eris.",
                "Su superficie resulta mucho menos reflectante que la de Eris.",
                "El nombre Disnomia alude al desorden legal en la mitología griega.",
                "El telescopio Hubble ha contribuido a estudiar su órbita.",
                "La rotación de Eris parece estar sincronizada con el periodo orbital de Disnomia.",
                "Las observaciones milimétricas de ALMA han permitido estudiar su tamaño." });

        Add("Pluto", "Plutón", D,
            new[] {
                "fue descubierto por Clyde Tombaugh en 1930",
                "fue reclasificado como planeta enano en 2006",
                "posee una región brillante con forma de corazón",
                "tiene una gran luna llamada Caronte",
                "fue sobrevolado por New Horizons en julio de 2015",
                "tarda aproximadamente 248 años en completar una órbita solar",
                "tiene cinco satélites conocidos, entre ellos Nix e Hidra",
                "posee una tenue atmósfera de nitrógeno",
                "lleva el nombre del dios romano del inframundo",
                "tiene una gran llanura de hielo de nitrógeno llamada Sputnik Planitia" },
            new[] {
                "Clyde Tombaugh descubrió Plutón en 1930.",
                "En 2006 la UAI lo reclasificó como planeta enano.",
                "New Horizons lo visitó el 14 de julio de 2015.",
                "Su diámetro es de aproximadamente 2.377 km.",
                "Un año plutoniano dura cerca de 248 años terrestres.",
                "Su luna Caronte mide aproximadamente la mitad de su diámetro.",
                "Sputnik Planitia alberga una inmensa llanura de hielos volátiles.",
                "Su atmósfera tenue está dominada por nitrógeno.",
                "Su órbita está inclinada unos 17 grados respecto a la eclíptica.",
                "Caronte, Estigia, Nix, Cerbero e Hidra son sus cinco lunas conocidas." });
    }
}
