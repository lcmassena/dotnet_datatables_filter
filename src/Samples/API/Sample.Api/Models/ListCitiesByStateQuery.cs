using Massena.DataTables.Query.Extensions.Model;

namespace Sample.Api.Models
{
    /// <summary>
    /// Representa os parâmetros de consulta para listagem de cidades por estado.
    /// Herda todas as propriedades de paginação, ordenação e filtro do <see cref="DataTablesQuery"/>,
    /// adicionando o critério de filtragem por unidade federativa (UF).
    /// </summary>
    public class ListCitiesByStateQuery : DataTablesQuery
    {
        /// <summary>
        /// Sigla do estado brasileiro cujas cidades devem ser listadas (ex.: "SP", "RJ").
        /// </summary>
        public string UF { get; set; }
    }
}
