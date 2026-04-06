using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Telefonszamok_Alap.Models
{
    public class AllData
    {
        public int Id { get; set; }
        public string IRSZ { get; set; }
        public string HelysegNev { get; set; }

        public string Vezeteknev { get; set; }
        public string Utonev { get; set; }
        public string Lakcim { get; set; }

        public string Telefonszam { get; set; }
    }
}
