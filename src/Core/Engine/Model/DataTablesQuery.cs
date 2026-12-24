using System.Collections.Generic;

namespace Massena.DataTables.Query.Extensions.Model
{

    // {"page":1,"itemsPerPage":10,"sortBy":[],"sortDesc":[],"groupBy":[],"groupDesc":[],"mustSort":false,"multiSort":false}

    /// <summary>
    /// Representa os parâmetros de consulta enviados pelo componente Vue DataTable (v-data-table).
    /// </summary>
    public class VueDataTablesQuery
    {
        /// <summary>
        /// Número da página atual (base 1).
        /// </summary>
        public int Page { get; set; }

        /// <summary>
        /// Quantidade de itens a serem exibidos por página.
        /// </summary>
        public int ItemsPerPage { get; set; }

        /// <summary>
        /// Indica se a ordenação é obrigatória (sempre deve haver ao menos uma coluna ordenada).
        /// </summary>
        public bool MustSort { get; set; }

        /// <summary>
        /// Indica se a ordenação por múltiplas colunas está habilitada.
        /// </summary>
        public bool MultiSort { get; set; }

        /// <summary>
        /// Nomes das colunas pelas quais os dados serão ordenados.
        /// </summary>
        public IEnumerable<string> SortBy { get; set; }

        /// <summary>
        /// Direções de ordenação correspondentes às colunas em <see cref="SortBy"/>.
        /// <c>true</c> indica ordem descendente; <c>false</c>, ordem ascendente.
        /// </summary>
        public IEnumerable<bool> SortDesc { get; set; }

        /// <summary>
        /// Nomes das colunas pelas quais os dados serão agrupados.
        /// </summary>
        public IEnumerable<string> GroupBy { get; set; }

        /// <summary>
        /// Direções de ordenação dos grupos correspondentes às colunas em <see cref="GroupBy"/>.
        /// </summary>
        public IEnumerable<string> GroupDesc { get; set; }

        /// <summary>
        /// Definições dos cabeçalhos/colunas da tabela, incluindo filtros por coluna.
        /// </summary>
        public IEnumerable<Header> Headers { get; set; }

        /// <summary>
        /// Representa a definição de um cabeçalho/coluna do Vue DataTable, incluindo seu filtro.
        /// </summary>
        public class Header {
            /// <summary>
            /// Texto de exibição do cabeçalho da coluna.
            /// </summary>
            public string Text { get;set; }

            /// <summary>
            /// Nome do campo de dados correspondente à propriedade do ViewModel.
            /// Utilizado para mapear a coluna à propriedade do objeto via reflexão.
            /// </summary>
            public string Value { get; set; }

            /// <summary>
            /// Valor de filtro a ser aplicado nesta coluna.
            /// Se não vazio, restringe os resultados aos registros que atendam ao critério.
            /// </summary>
            public string Filter { get; set; }
        }
    }




    /// <summary>
    /// Representa os parâmetros de consulta enviados pela biblioteca DataTables.net.
    /// Contém informações de paginação, ordenação, busca e filtros customizados.
    /// </summary>
    public class DataTablesQuery
    {
        /// <summary>
        /// Inicializa uma nova instância com o valor padrão de <see cref="Length"/> igual a 10.
        /// </summary>
        public DataTablesQuery()
        {
            Length = 10;
        }

        /// <summary>
        /// Configurações de busca aplicadas globalmente ou por coluna.
        /// </summary>
        public class SearchSettings
        {
            /// <summary>
            /// Inicializa as configurações de busca com o valor e a indicação de regex.
            /// </summary>
            /// <param name="value">Termo de busca.</param>
            /// <param name="regex">Indica se o termo deve ser interpretado como expressão regular.</param>
            public SearchSettings(string value, bool regex)
            {
                Value = value;
                Regex = regex;
            }

            /// <summary>
            /// Termo de busca digitado pelo usuário.
            /// </summary>
            public string Value { get; set; }

            /// <summary>
            /// Indica se o valor de busca deve ser interpretado como expressão regular.
            /// </summary>
            public bool Regex { get; set; }
        }

        /// <summary>
        /// Define os metadados de uma coluna da tabela, incluindo suas configurações de busca.
        /// </summary>
        public class Column
        {
            /// <summary>
            /// Nome do campo de dados correspondente à propriedade do ViewModel.
            /// Utilizado para mapear a coluna à propriedade do objeto via reflexão.
            /// </summary>
            public string Data { get; set; }

            /// <summary>
            /// Nome de exibição da coluna. Utilizado como referência alternativa ao <see cref="Data"/>.
            /// </summary>
            public string Name { get; set; }

            /// <summary>
            /// Indica se a coluna permite busca individual por coluna.
            /// </summary>
            public bool Searchable { get; set; }

            /// <summary>
            /// Indica se a coluna permite ordenação.
            /// </summary>
            public bool Orderable { get; set; }

            /// <summary>
            /// Configurações de busca específicas desta coluna, incluindo o termo e a flag de regex.
            /// </summary>
            public SearchSettings Search { get; set; }
        }

        /// <summary>
        /// Define a ordenação a ser aplicada em uma coluna específica.
        /// </summary>
        public class Ordination
        {
            /// <summary>
            /// Índice (base 0) da coluna em <see cref="DataTablesQuery.Columns"/> que será ordenada.
            /// </summary>
            public int Column { get; set; }

            /// <summary>
            /// Direção da ordenação. Valores aceitos: <c>"asc"</c> (ascendente) ou <c>"desc"</c> (descendente).
            /// </summary>
            public string Dir { get; set; }
        }

        /// <summary>
        /// Contador de vezes que o grid foi renderizado/filtrado. Deve ser retornado intacto na resposta
        /// para que o DataTables.net possa correlacionar as respostas assíncronas.
        /// </summary>
        public int Draw { get; set; }

        /// <summary>
        /// Lista de colunas definidas no grid, incluindo configurações de busca e ordenação por coluna.
        /// </summary>
        public List<Column> Columns { get; set; }

        /// <summary>
        /// Especificações de ordenação a serem aplicadas, em ordem de prioridade.
        /// </summary>
        public List<Ordination> Order { get; set; }

        /// <summary>
        /// Índice do primeiro registro a ser retornado (base 0). Utilizado para paginação via Skip.
        /// </summary>
        public int Start { get; set; }

        /// <summary>
        /// Quantidade de registros a serem exibidos por página. Padrão: <c>10</c>.
        /// </summary>
        public int Length { get; set; }

        /// <summary>
        /// Configurações de busca global aplicada a todas as colunas pesquisáveis simultaneamente.
        /// </summary>
        public SearchSettings Search { get; set; }

        /// <summary>
        /// Define um filtro customizado para uma coluna específica, independente da busca padrão do DataTables.net.
        /// </summary>
        public class Filter
        {
            /// <summary>
            /// Nome do campo/propriedade a ser filtrado. Deve corresponder ao nome da propriedade no ViewModel.
            /// </summary>
            public string Field { get; set; }

            /// <summary>
            /// Valor utilizado como critério de filtro. Será convertido para o tipo da propriedade quando necessário.
            /// </summary>
            public string Value { get; set; }
        }

        /// <summary>
        /// Lista de filtros customizados por coluna, aplicados como cláusulas AND na query.
        /// </summary>
        public List<Filter> Filters { get; set; }

    }
}
