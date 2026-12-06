using System;
using System.Collections.Generic;

namespace PokemonColony
{
    // 从 PokeWorld RideSpecies093.xml 生成的骑乘/飞行物种表。
    public static class PokemonRideCatalog
    {
        private static readonly HashSet<string> GroundRide = new HashSet<string>(StringComparer.Ordinal)
        {
            "abomasnow", "absol", "aggron", "altaria", "arbok", "arcanine", "arceus", "arctovish", "arctozolt", "aurorus", "avalugg", "bastiodon", "beartic", "bewear", "blastoise", "bouffalant", "camerupt", "centiskorch", "charizard", "chesnaught", "coalossal", "cobalion", "copperajah", "corviknight", "crustle", "dialga", "dodrio", "donphan", "dracovish", "dracozolt", "dragapult", "dragonite", "drampa", "drapion", "drednaw", "dubwool", "emboar", "empoleon", "entei", "eternatus", "exploud", "feraligatr", "flygon", "furret", "garchomp", "gigalith", "girafarig", "giratina", "glastrier", "gliscor", "gogoat", "goodra", "groudon", "haxorus", "hippowdon", "houndoom", "incineroar", "kangaskhan", "krookodile", "kyurem", "luxray", "mamoswine", "manectric", "meganium", "melmetal", "metagross", "mightyena", "mudsdale", "necrozma", "nidoking", "nidoqueen", "obstagoon", "onix", "palkia", "pangoro", "piloswine", "pyroar", "raikou", "rampardos", "rapidash", "reshiram", "rhydon", "rhyhorn", "rhyperior", "rillaboom", "salamence", "salazzle", "sandaconda", "sawsbuck", "sceptile", "scolipede", "serperior", "silvally", "sizzlipede", "skarmory", "slaking", "snorlax", "solgaleo", "spectrier", "stantler", "staraptor", "steelix", "stoutland", "suicune", "swampert", "talonflame", "tauros", "terrakion", "togekiss", "torterra", "tropius", "turtonator", "typhlosion", "tyranitar", "tyrantrum", "ursaring", "venusaur", "virizion", "xerneas", "zacian", "zamazenta", "zebstrika", "zekrom", "zygarde"
        };

        private static readonly HashSet<string> FlyRide = new HashSet<string>(StringComparer.Ordinal)
        {
            "aerodactyl", "altaria", "arceus", "archen", "archeops", "articuno", "beautifly", "braviary", "butterfree", "celesteela", "charizard", "chatot", "combee", "corviknight", "corvisquire", "cramorant", "crobat", "dartrix", "delibird", "dodrio", "doduo", "dragapult", "dragonite", "drampa", "drifblim", "drifloon", "ducklett", "emolga", "eternatus", "farfetchd", "fearow", "flapple", "fletchinder", "fletchling", "flygon", "garchomp", "genesect", "giratina", "gligar", "gliscor", "golbat", "golurk", "gyarados", "hawlucha", "honchkrow", "hooh", "hoothoot", "hoppip", "hydreigon", "jumpluff", "kyurem", "landorus", "latias", "latios", "ledian", "ledyba", "lugia", "lunala", "mandibuzz", "mantine", "mantyke", "masquerain", "mew", "minior", "moltres", "mothim", "murkrow", "naganadel", "natu", "ninjask", "noctowl", "noibat", "noivern", "oricorio", "pelipper", "pidgeot", "pidgeotto", "pidgey", "pidove", "pikipek", "rayquaza", "reshiram", "rookidee", "rowlet", "rufflet", "salamence", "scyther", "sigilyph", "skarmory", "skiploom", "spearow", "staraptor", "staravia", "starly", "swablu", "swanna", "swellow", "swoobat", "taillow", "talonflame", "tapukoko", "thundurus", "togekiss", "togetic", "tornadus", "toucannon", "tranquill", "tropius", "trumbeak", "unfezant", "vespiquen", "vibrava", "vikavolt", "vivillon", "volcarona", "vullaby", "wingull", "woobat", "xatu", "yanma", "yanmega", "yveltal", "zapdos", "zekrom", "zubat"
        };

        public static bool CanGroundRide(string speciesKey)
        {
            return !string.IsNullOrEmpty(speciesKey) && GroundRide.Contains(speciesKey);
        }

        public static bool CanFly(string speciesKey)
        {
            return !string.IsNullOrEmpty(speciesKey) && FlyRide.Contains(speciesKey);
        }
    }
}
