using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class SyotaTuloksetViewModel
	{
        public int KierrosID { get; set; }
        public int GolfkenttaID { get; set; }
        public List<KierrosTulosViewModel> Reikatulokset { get; set; }
    }
    public class KierrosTulosViewModel
    {
        public int ReikaID { get; set; }
        public int ReikaNumero { get; set; }
        public int Par { get; set; }
        public int Lyonnit { get; set; }
    }
 
}