using GolfProjekti.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class GolfkenttaArvosteluViewModel
	{
        public Golfkentta Golfkentta { get; set; }
        public double? Keskiarvo { get; set; }
    }
}