using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class NaytaScrambleTulosViewModel
	{
        public string JoukkueNimi { get; set; }
        public List<ScrambleViewModel> Reikatulokset { get; set; }
        public int Yhteislyonnit { get; set; }
    }
    public class ScrambleViewModel
    {
        public int ReikaNumero { get; set; }
        public int Lyonnit { get; set; }
        public int Par { get; set; }
    }
}