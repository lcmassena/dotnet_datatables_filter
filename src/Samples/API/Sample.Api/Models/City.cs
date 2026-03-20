using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Sample.Api.Models
{
    /// <summary>
    /// Representa um município brasileiro com sua sigla de estado.
    /// </summary>
    public class City
    {
        /// <summary>
        /// Sigla do estado brasileiro ao qual o município pertence (ex.: "SP", "RJ", "AC").
        /// </summary>
        public string UF { get; set; }

        /// <summary>
        /// Nome do município.
        /// </summary>
        public string Name { get; set; }

    }
}
