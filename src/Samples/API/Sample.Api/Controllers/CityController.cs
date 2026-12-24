using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Massena.DataTables.Query.Extensions.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Sample.Api.Models;
using Sample.Api.Repository;

namespace Sample.Api.Controllers
{
    /// <summary>
    /// Controller responsável pelos endpoints de consulta de cidades brasileiras.
    /// Expõe operações de busca simples e listagem paginada/filtrada via DataTables.net.
    /// </summary>
    [Produces("application/json")]
    [Route("api")]
    public class CityController : Controller
    {
        private ICityRepository CityRepo;

        /// <summary>
        /// Inicializa o controller com o repositório de cidades injetado via DI.
        /// </summary>
        /// <param name="cityRepository">Implementação do repositório de cidades.</param>
        public CityController(ICityRepository cityRepository) => CityRepo = cityRepository;


        /// <summary>
        /// Retorna uma cidade pelo seu nome exato.
        /// </summary>
        /// <param name="name">Nome da cidade a ser buscada.</param>
        /// <returns>O objeto <see cref="City"/> correspondente, ou <see langword="null"/> se não encontrado.</returns>
        [HttpGet]
        [Route("city/{name}")]
        public City ByName(string name)
        {
            return CityRepo.GetCityByName(name);
        }

        /// <summary>
        /// Retorna todas as cidades de um estado (UF) específico.
        /// </summary>
        /// <param name="uf">Sigla do estado brasileiro (ex.: "SP", "RJ").</param>
        /// <returns>Coleção de <see cref="City"/> pertencentes ao estado informado.</returns>
        [HttpGet]
        [Route("cities/of/{uf}")]
        public IEnumerable<City> GetStateCities(string uf)
        {
            return CityRepo.GetCities(uf);
        }

        /// <summary>
        /// Retorna uma lista paginada e filtrada de cidades de um estado, compatível com DataTables.net.
        /// Aplica os filtros, ordenação e paginação definidos no corpo da requisição antes de materializar a query.
        /// </summary>
        /// <param name="query">
        /// Parâmetros de consulta do DataTables.net, incluindo UF, filtros, ordenação e paginação.
        /// </param>
        /// <returns>
        /// Um <see cref="DataTablesResponse{City}"/> contendo os dados paginados e os totais de registros.
        /// </returns>
        [HttpPost]
        [Route("cities/list")]
        public DataTablesResponse<City> ListStateCities([FromBody] ListCitiesByStateQuery query)
        {
            return CityRepo.GetCitiesFiltered(query);
        }
    }
}