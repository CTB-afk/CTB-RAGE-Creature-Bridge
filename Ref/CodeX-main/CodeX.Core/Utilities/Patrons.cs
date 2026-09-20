using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeX.Core.Utilities
{
    public static class Patrons
    {
        public static string CodeContributorInfo = "Much love to my code contributor friends who have directly provided code for the engine and supported games:";
        public static string[] CodeContributors =
        {
            "nta", "Disquse", "alexguirre", "CP", "skylumz", "colton", "Ktoś", "Mars", "Neos", "Western"
        };
        public static string[] UberTier = //~$50 or more contributors
        {
            "CitizenFX", "DurtyFree", "Plutoren", "Ilya", "GoldRushRoleplay", "Waqas Khan", "Ronyn", "Tobii",
            "Cradz", "Team Fast and Furious", "Razed", "r4venw", "Section80", "Tafé", "Modifiver", "dvCyn", 
            "M8-4-Life", "AvarianKnight", "K4MB1 MAPS", "Kono 5Alive", "Branjer", "PeShor", "Arian Coipel", 
            "Free2bMe 4Rp", "Vans123", "Akthurya", "Sokar Tarcisius", "skylumz", "Tomek", "Lucas7yoshi", 
            "Ambitioneers Team", "Mars", "FairPlay Gaming", "Jan Moo", "LolyPok", "UncleJust", "WhyEm", 
            "Otf_Chicowade", "Gogsi123", "Karl Marx", "Iptestcs", "Rxjc", "Gabz", "robert whitewick", 
            "Ričard Lekaj", "DRB Studios", "Massimo Cerea", "Ken Cornish", "Bradley Chamberlain", "Alexa Ellis", 
            "Alex", "Sillytoots", "Enrico Balabio", "Damian", "Gigz_M", "TheIvaneh", "MrTimmyyTV", "Dirk Kindel", 
            "Sirec Studio", "Winchester", "Devin Turner", "MrBrown1999", "Sajith Dilan Lalinda", "Luca Forsch", 
            "Qwardnaffle", "Nuclear Wolves", "Sebastian Zahle Borgensgaard", "DaFischers", 
        };
        public static string[] MidTier = //~$25 or more contributors
        {
            "IAMGROOT", "Kieran Dalley", "Jackyfied", "Ked", "quentin", "tt", "Loren Vidican", "Tez2", 
            "Максим Степанов", "MikeZeen", "Voxaxe", "Melody", "Chocola", "Slytherin Prongs 79", "olympeek", 
            "Dav_Renz", "OSG Development", "Lamont Cranston", "cristian manica", "FABIEN PERNEL", "Math", 
            "Dekurwinator", "Francesco Ceravolo", "Gabriel Guse de Souza", "Mr_Beast 1098", "Disquse", 
            "Solace_Agent", "Sarge", "Damian Forrisi", "David Smith", "Francisco Jose Nuñez-Polo", "Redneckslayer94", 
            "Marco", "paul selvli", "Kamikun", "Zack Papakritikos", "Ga-life", "RicX", "Mentozz", "Jean Ropke", 
            "Justen Held-Gottschalk", "DoluTattoo", "BadassBaboon", "BrunX", "of-ravens-claw", "Big Gucci Nelson",
            "Liryen", "younggame tv", "Wildbrick", "Jake", "SuSpectNo01", "Korioz", "Luis Lei", "Master Fighter", 
            "KamCio", "E SWAMP", "k4mb1 maps", "Clarkey The Ozzy", "TMAD", "Dead P1xl", "Brian Hicks", 
            "NoNaMe Steam", "Motiv Studios", "Lady Em", "Marin", "THH_Irish", "Kovy Live", "Nenzar", "BHmaster", 
            "Chris Babarskas", "KingHabibi", "Arsen Spielberg", "Denson", "Bryan WB", "Marc Petermann", 
            "DJDosKiller", "Ashley Jones", "Sebastian Gładki", "SevenLife  On Air", "mark crouch", "Josh B",
            "Bryn Llewelyn-Jones", "WildLands RP", "M Berton", "UHDFreddyEST", "Bernd Schaft", "Der wilde Westen", 
            "Jacob Degeffa", "Frm", "Adnan Berandai", "tarchomper", "NinjaJessica", "Titanlords", 
            "Max Shaughnessy", "Red Life", "3GM Gamemodels", "ook3d", "Pedro", "Etienne Bourgade", "LUKY00010",
        };
        public static string Thanks = "My eternal gratitude to anyone who has donated, your continued support helps to make this project possible.";
        public static string Apology = "(if your name should be on this list or you want it removed, please contact me on Discord)";

        public static string[] All;
        public static string[] AllPatrons;
        static Patrons()
        {
            var list = new List<string>();
            list.AddRange(CodeContributors);
            list.AddRange(UberTier);
            list.AddRange(MidTier);
            All = list.ToArray();
            list.Clear();
            list.AddRange(UberTier);
            list.AddRange(MidTier);
            AllPatrons = list.ToArray();
        }


        public static string PatronOfTheMoment(out string type)
        {
            var rnd = new Random();
            var i = rnd.Next(All.Length);
            type = (i < CodeContributors.Length) ? "Contributor" : "Patron";
            return All[i];
        }
        public static string PatronOfTheMoment()
        {
            return PatronOfTheMoment(out _);
        }

        public static string PatronNumberplate()
        {
            var patron = PatronOfTheMoment();
            var len = Math.Min(patron.Length, 8);
            var lpt = patron.Substring(0, len).Replace(" ", "-");
            return lpt;
        }

    }
}
