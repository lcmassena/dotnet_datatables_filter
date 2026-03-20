using Massena.DataTables.Query.Extensions.Model;
using Sample.Api.Models;
using System.Linq;

namespace Sample.Api.Repository
{
    /// <summary>
    /// Define o contrato do repositório de cidades, provendo acesso a dados de municípios brasileiros.
    /// </summary>
    public interface ICityRepository
    {
        /// <summary>
        /// Recupera uma cidade pelo seu nome exato.
        /// </summary>
        /// <param name="name">Nome da cidade a ser buscada.</param>
        /// <returns>O objeto <see cref="City"/> correspondente, ou <see langword="null"/> se não encontrado.</returns>
        City GetCityByName(string name);

        /// <summary>
        /// Retorna uma query não materializada de cidades de um estado específico.
        /// Permite que filtros adicionais sejam compostos antes da execução.
        /// </summary>
        /// <param name="uf">Sigla do estado brasileiro (ex.: "SP", "RJ"). Comparação case-insensitive.</param>
        /// <returns><see cref="IQueryable{City}"/> pronto para composição de filtros LINQ.</returns>
        IQueryable<City> GetCities(string uf);

        /// <summary>
        /// Retorna uma lista paginada e filtrada de cidades com base nos parâmetros do DataTables.net.
        /// </summary>
        /// <param name="query">
        /// Parâmetros de consulta, incluindo UF, filtros por coluna, ordenação e paginação.
        /// </param>
        /// <returns>
        /// Um <see cref="DataTablesResponse{City}"/> contendo os dados filtrados, paginados
        /// e os totais de registros para uso pelo DataTables.net.
        /// </returns>
        DataTablesResponse<City> GetCitiesFiltered(ListCitiesByStateQuery query);
    }
}
