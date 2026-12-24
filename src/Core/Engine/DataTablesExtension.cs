using Massena.DataTables.Query.Extensions.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using static Massena.DataTables.Query.Extensions.Model.DataTablesQuery;
using static Massena.DataTables.Query.Extensions.Model.VueDataTablesQuery;

namespace Massena.DataTables.Query.Extensions
{
    public static class QueryableExtensions
    {

        #region VueDataTable

        /// <summary>
        /// Aplica o filtro do DataTables na consulta. 
        /// </summary>
        /// <typeparam name="TQueryDataType">Tipo do objeto que será retornado no DataTablesResponse, oriundo da query</typeparam>
        /// <typeparam name="TResponse">Tipo de response que será enviado, contendo o <paramref name="TQueryDataType"/>. Esse objeto precisa herdar de <seealso cref="DataTablesResponse<>" /></typeparam>
        /// <param name="source">Query não materializada que será utilizada para aplicação do filtro e ordenação</param>
        /// <param name="query">Objeto query do datatables, contendo os filtros e a ordenação</param>
        /// <returns>Esse método irá materializar a query, aplicando os filtros e a ordenação do DataTables</returns>
        public static Task<TResponse> FilterDataTableAsync<TQueryDataType, TResponse>(this IQueryable<TQueryDataType> source, VueDataTablesQuery query, CancellationToken cancellationToken) where TResponse : DataTablesResponse<TQueryDataType>, new()
        {
            return Task.Run(() => FilterDataTable<TQueryDataType, TResponse>(source, query), cancellationToken);
        }

        /// <summary>
        /// Aplica o filtro do DataTables na consulta. 
        /// </summary>
        /// <typeparam name="TQueryDataType">Tipo do objeto que será retornado no DataTablesResponse, oriundo da query</typeparam>
        /// <typeparam name="TResponse">Tipo de response que será enviado, contendo o <paramref name="TQueryDataType"/>. Esse objeto precisa herdar de <seealso cref="DataTablesResponse<>" /></typeparam>
        /// <param name="source">Query não materializada que será utilizada para aplicação do filtro e ordenação</param>
        /// <param name="query">Objeto query do datatables, contendo os filtros e a ordenação</param>
        /// <returns>Esse método irá materializar a query, aplicando os filtros e a ordenação do DataTables</returns>
        public static TResponse FilterDataTable<TQueryDataType, TResponse>(this IQueryable<TQueryDataType> source, VueDataTablesQuery query) where TResponse : DataTablesResponse<TQueryDataType>, new()
        {
            var originalSource = source;
            var totalRecords = source.Count();
            var recordsFiltered = totalRecords;

            if (query == null)
                source = source.Take(10);

            if (query != null)
            {
                //TODO: implement a column filter
                //source = source.TryApplyFilter(query);
                source = source.TryApplySearch(query);

                if (originalSource != source) //Prevent a double count for same result
                {
                    recordsFiltered = source.Count();
                    totalRecords = recordsFiltered; //On VueDT, the total should reflect the filtered count
                }

                if (query.ItemsPerPage >= 0)
                    source = source.Skip((query.Page - 1) * query.ItemsPerPage).Take(query.ItemsPerPage);

                source = source.TryApplyOrder(query);
            }

            return new TResponse()
            {
                RecordsTotal = totalRecords,
                RecordsFiltered = recordsFiltered,
                Data = source.ToList()
            };
        }

        /// <summary>
        /// Aplica a ordenação à query com base nos parâmetros do <see cref="VueDataTablesQuery"/>.
        /// Utiliza expressões LINQ dinâmicas para construir as cláusulas OrderBy/ThenBy.
        /// </summary>
        /// <typeparam name="T">Tipo dos elementos da query.</typeparam>
        /// <param name="source">Query não materializada sobre a qual a ordenação será aplicada.</param>
        /// <param name="query">Parâmetros do Vue DataTable contendo as colunas e direções de ordenação.</param>
        /// <returns>A query com a ordenação aplicada, ou a query original se não houver colunas de ordenação válidas.</returns>
        private static IQueryable<T> TryApplyOrder<T>(this IQueryable<T> source, VueDataTablesQuery query)
        {
            int count = 0;

            if (query?.SortBy?.Where(x => !string.IsNullOrEmpty(x)).Any() == true)
            {
                try
                {
                    var properties = typeof(T).GetProperties();
                    Expression expression = source.Expression;
                    query.SortBy.ToList().ForEach(column =>
                    {
                        if (properties.Any(x => x.Name.Equals(column, StringComparison.OrdinalIgnoreCase)))
                        {
                            var parameter = Expression.Parameter(typeof(T), Constants.X);
                            var selector = Expression.PropertyOrField(parameter, column);
                            var method = (query.SortDesc?.FirstOrDefault() ?? false) ?
                                (count == 0 ? Constants.OrderByDescending : Constants.ThenByDescending) :
                                (count == 0 ? Constants.OrderBy : Constants.ThenBy);

                            expression = Expression.Call(typeof(Queryable), method, new Type[] { source.ElementType, selector.Type }, expression, Expression.Quote(Expression.Lambda(selector, parameter)));
                        }
                        count++;
                    });

                    if (count > 0)
                        source = source.Provider.CreateQuery<T>(expression);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.Message);
                }
            }
            return source;
        }

        // private static IQueryable<T> TryApplyFilter<T>(this IQueryable<T> source, VueDataTablesQuery query)
        // {
        //     if (query.Filters != null && query.Filters.Any())
        //     {
        //         try
        //         {
        //             //Only retrieve properties listed on query
        //             var properties = typeof(T)
        //             .GetProperties()
        //             .Where(x => query.Filters.Any(p => p.Field.Equals(x.Name, StringComparison.OrdinalIgnoreCase)));

        //             query.Filters.ForEach(filter =>
        //             {
        //                 var property = properties.SingleOrDefault(x => x.Name.Equals(filter.Field, StringComparison.OrdinalIgnoreCase));
        //                 if (property != null)
        //                     source = source.BuildWhereAndQuery(property, filter.Value);
        //             });
        //         }
        //         catch
        //         {

        //         }
        //     }

        //     return source;
        // }

        /// <summary>
        /// Aplica filtros de busca por coluna à query com base nos cabeçalhos do <see cref="VueDataTablesQuery"/>.
        /// Cada <see cref="VueDataTablesQuery.Header"/> com valor de filtro não vazio gera uma cláusula Where AND.
        /// Para propriedades do tipo <see langword="string"/>, utiliza <c>Contains</c>; para outros tipos, converte e compara por igualdade.
        /// </summary>
        /// <typeparam name="T">Tipo dos elementos da query.</typeparam>
        /// <param name="source">Query não materializada sobre a qual o filtro será aplicado.</param>
        /// <param name="query">Parâmetros do Vue DataTable contendo os cabeçalhos com filtros a aplicar.</param>
        /// <returns>A query com os filtros de busca aplicados, ou a query original se não houver filtros válidos.</returns>
        private static IQueryable<T> TryApplySearch<T>(this IQueryable<T> source, VueDataTablesQuery query)
        {
            if (query?.Headers?.Where(x => !string.IsNullOrEmpty(x.Value) && !string.IsNullOrEmpty(x.Filter)).Any() == true)
            {
                var columns = new List<Header>();
                //Just add valid columns with filter
                columns.AddRange(
                    query.Headers
                    .Where(x => x.Value != null && !string.IsNullOrEmpty(x.Value) && !string.IsNullOrEmpty(x.Filter))
                );
                //Get only referenced columns and not generic
                var properties = typeof(T)
                            .GetProperties()
                            .Where(x => !x.PropertyType.IsGenericType)
                            .Where(x => columns.Any(c => c.Value.Equals(x.Name, StringComparison.OrdinalIgnoreCase)))
                            .ToList();

                columns.ForEach(column =>
                {
                    try
                    {
                        List<Expression> predicates = new List<Expression>();
                        ParameterExpression parameter = Expression.Parameter(typeof(T), Constants.X);

                        properties.ForEach(property =>
                        {
                            if (!column.Value.Equals(property.Name, StringComparison.OrdinalIgnoreCase))
                                return;

                            Expression selector = Expression.PropertyOrField(parameter, property.Name);
                            Expression predicate = selector.BuildPredicate(property, column.Filter);

                            if (predicate != null)
                                predicates.Add(predicate);
                        });

                        source = source.BuildWhereOrQuery(predicates, parameter);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.Message);
                    }
                });
            }
            return source;
        }


        #endregion


        #region DataTablesNet

        /// <summary>
        /// Aplica o filtro do DataTables na consulta. 
        /// </summary>
        /// <typeparam name="TQueryDataType">Tipo do objeto que será retornado no DataTablesResponse, oriundo da query</typeparam>
        /// <typeparam name="TResponse">Tipo de response que será enviado, contendo o <paramref name="TQueryDataType"/>. Esse objeto precisa herdar de <seealso cref="DataTablesResponse<>" /></typeparam>
        /// <param name="source">Query não materializada que será utilizada para aplicação do filtro e ordenação</param>
        /// <param name="query">Objeto query do datatables, contendo os filtros e a ordenação</param>
        /// <returns>Esse método irá materializar a query, aplicando os filtros e a ordenação do DataTables</returns>
        public static Task<TResponse> FilterDataTableAsync<TQueryDataType, TResponse>(this IQueryable<TQueryDataType> source, DataTablesQuery query, CancellationToken cancellationToken) where TResponse : DataTablesResponse<TQueryDataType>, new()
        {
            return Task.Run(() => FilterDataTable<TQueryDataType, TResponse>(source, query), cancellationToken);
        }

        /// <summary>
        /// Aplica o filtro do DataTables na consulta. 
        /// </summary>
        /// <typeparam name="TQueryDataType">Tipo do objeto que será retornado no DataTablesResponse, oriundo da query</typeparam>
        /// <typeparam name="TResponse">Tipo de response que será enviado, contendo o <paramref name="TQueryDataType"/>. Esse objeto precisa herdar de <seealso cref="DataTablesResponse<>" /></typeparam>
        /// <param name="source">Query não materializada que será utilizada para aplicação do filtro e ordenação</param>
        /// <param name="query">Objeto query do datatables, contendo os filtros e a ordenação</param>
        /// <returns>Esse método irá materializar a query, aplicando os filtros e a ordenação do DataTables</returns>
        public static TResponse FilterDataTable<TQueryDataType, TResponse>(this IQueryable<TQueryDataType> source, DataTablesQuery query) where TResponse : DataTablesResponse<TQueryDataType>, new()
        {
            var originalSource = source;
            var totalRecords = source.Count();
            var recordsFiltered = totalRecords;

            if (query == null)
                source = source.Take(10);

            if (query != null)
            {
                source = source.TryApplyOrder(query);
                source = source.TryApplyFilter(query);
                source = source.TryApplySearch(query);

                if (originalSource != source) //Prevent a double count for same result
                    recordsFiltered = source.Count();

                source = source.Skip(query.Start).Take(query.Length);
            }

            return new TResponse()
            {
                RecordsTotal = totalRecords,
                RecordsFiltered = recordsFiltered,
                Data = source.ToList()
            };
        }

        /// <summary>
        /// Aplica a ordenação à query com base nos parâmetros do <see cref="DataTablesQuery"/>.
        /// Utiliza expressões LINQ dinâmicas para construir as cláusulas OrderBy/ThenBy a partir
        /// das especificações de coluna e direção presentes em <see cref="DataTablesQuery.Order"/>.
        /// </summary>
        /// <typeparam name="T">Tipo dos elementos da query.</typeparam>
        /// <param name="source">Query não materializada sobre a qual a ordenação será aplicada.</param>
        /// <param name="query">Parâmetros do DataTables.net contendo as colunas e direções de ordenação.</param>
        /// <returns>A query com a ordenação aplicada, ou a query original se não houver ordens definidas.</returns>
        private static IQueryable<T> TryApplyOrder<T>(this IQueryable<T> source, DataTablesQuery query)
        {
            int count = 0;

            if (query.Order != null && query.Order.Any())
            {
                try
                {
                    var properties = typeof(T).GetProperties();
                    Expression expression = source.Expression;
                    query.Order.ForEach(item =>
                    {
                        var column = query.Columns.ElementAt(item.Column);
                        if (column != null && properties.Any(x => x.Name == column.Data))
                        {
                            var parameter = Expression.Parameter(typeof(T), Constants.X);
                            var selector = Expression.PropertyOrField(parameter, column.Data);
                            var method = string.Equals(item.Dir, Constants.Desc, StringComparison.OrdinalIgnoreCase) ?
                                (count == 0 ? Constants.OrderByDescending : Constants.ThenByDescending) :
                                (count == 0 ? Constants.OrderBy : Constants.ThenBy);
                            expression = Expression.Call(typeof(Queryable), method, new Type[] { source.ElementType, selector.Type }, expression, Expression.Quote(Expression.Lambda(selector, parameter)));
                        }
                        count++;
                    });

                    if (count > 0)
                        source = source.Provider.CreateQuery<T>(expression);
                }
                catch
                {

                }
            }
            return source;
        }

        /// <summary>
        /// Aplica filtros de coluna personalizados à query com base na lista <see cref="DataTablesQuery.Filters"/>.
        /// Cada filtro gera uma cláusula Where AND que restringe os resultados ao valor informado.
        /// Para propriedades do tipo <see langword="string"/>, utiliza <c>Contains</c>; para outros tipos, converte e compara por igualdade.
        /// Erros de conversão ou reflexão são silenciados e o filtro é ignorado.
        /// </summary>
        /// <typeparam name="T">Tipo dos elementos da query.</typeparam>
        /// <param name="source">Query não materializada sobre a qual os filtros serão aplicados.</param>
        /// <param name="query">Parâmetros do DataTables.net contendo a lista de filtros customizados.</param>
        /// <returns>A query com os filtros aplicados, ou a query original se não houver filtros.</returns>
        private static IQueryable<T> TryApplyFilter<T>(this IQueryable<T> source, DataTablesQuery query)
        {
            if (query.Filters != null && query.Filters.Any())
            {
                try
                {
                    //Only retrieve properties listed on query
                    var properties = typeof(T)
                    .GetProperties()
                    .Where(x => query.Filters.Any(p => p.Field.Equals(x.Name, StringComparison.OrdinalIgnoreCase)));

                    query.Filters.ForEach(filter =>
                    {
                        var property = properties.SingleOrDefault(x => x.Name.Equals(filter.Field, StringComparison.OrdinalIgnoreCase));
                        if (property != null)
                            source = source.BuildWhereAndQuery(property, filter.Value);
                    });
                }
                catch
                {

                }
            }

            return source;
        }

        /// <summary>
        /// Aplica filtros de busca por coluna à query com base nas colunas do <see cref="DataTablesQuery"/>.
        /// Apenas colunas com valor de busca não vazio e campo <c>Data</c> definido são consideradas.
        /// Para propriedades do tipo <see langword="string"/>, utiliza <c>Contains</c>; para outros tipos, converte e compara por igualdade.
        /// Múltiplos predicados sobre a mesma coluna são combinados com OR.
        /// </summary>
        /// <typeparam name="T">Tipo dos elementos da query.</typeparam>
        /// <param name="source">Query não materializada sobre a qual o filtro de busca será aplicado.</param>
        /// <param name="query">Parâmetros do DataTables.net contendo as colunas com valores de busca.</param>
        /// <returns>A query com os filtros de busca aplicados, ou a query original se não houver filtros válidos.</returns>
        private static IQueryable<T> TryApplySearch<T>(this IQueryable<T> source, DataTablesQuery query)
        {
            if (query.Columns != null && query.Columns.Any())
            {
                var columns = new List<Column>();
                //Just add valid columns
                columns.AddRange(
                    query.Columns
                    .Where(x => x.Search != null && !string.IsNullOrEmpty(x.Search.Value))
                    .Where(x => !string.IsNullOrEmpty(x.Data))
                );
                //Get only referenced columns and not generic
                var properties = typeof(T)
                            .GetProperties()
                            .Where(x => !x.PropertyType.IsGenericType)
                            .Where(x => columns.Any(c => c.Name.Equals(x.Name, StringComparison.OrdinalIgnoreCase)))
                            .ToList();

                columns.ForEach(column =>
                {
                    try
                    {
                        List<Expression> predicates = new List<Expression>();
                        ParameterExpression parameter = Expression.Parameter(typeof(T), Constants.X);

                        properties.ForEach(property =>
                        {
                            if (!column.Data.Equals(property.Name, StringComparison.OrdinalIgnoreCase))
                                return;

                            Expression selector = Expression.PropertyOrField(parameter, property.Name);
                            Expression predicate = selector.BuildPredicate(property, column.Search.Value);

                            if (predicate != null)
                                predicates.Add(predicate);
                        });

                        source = source.BuildWhereOrQuery(predicates, parameter);
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine(ex.Message);
                    }
                });
            }
            return source;
        }

        #endregion



        /// <summary>
        /// Define constants strings used by DataTables.Net
        /// </summary>
        internal class Constants
        {
            public const string X = "x";
            public const string Contains = "Contains";
            public const string Where = "Where";
            public const string Desc = "desc";
            public const string OrderBy = "OrderBy";
            public const string ThenBy = "ThenBy";
            public const string OrderByDescending = "OrderByDescending";
            public const string ThenByDescending = "ThenByDescending";
        }

        /// <summary>
        /// Pega a query corrente, e injeta os parametros na clausula Where, usando a engine do Linq
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="source"></param>
        /// <param name="predicate"></param>
        /// <param name="parameter"></param>
        /// <returns></returns>
        private static IQueryable<T> InvokeQueryBuilder<T>(this IQueryable<T> source, Expression predicate, ParameterExpression parameter)
        {
            if (predicate == null || parameter == null)
                return source;

            var whereMethod = typeof(Queryable).GetMethods().Where(x => x.Name == Constants.Where && x.IsGenericMethodDefinition).First(m =>
            {
                return m.GetParameters().Count() == 2;
                //TODO: Put more restriction here to ensure selecting the right overload the first overload that has 2 parameters
            });

            var whereClause = Expression.Lambda<Func<T, bool>>(predicate, parameter);
            var genericMethod = whereMethod.MakeGenericMethod(typeof(T));
            return (IQueryable<T>)genericMethod.Invoke(genericMethod, new object[] { source, whereClause });
        }

        /// <summary>
        /// Combina múltiplas expressões de predicado com o operador lógico OR e aplica o resultado
        /// como uma cláusula Where na query via <see cref="InvokeQueryBuilder{T}"/>.
        /// Se a lista de expressões estiver vazia ou nula, a query é retornada sem alteração.
        /// </summary>
        /// <typeparam name="T">Tipo dos elementos da query.</typeparam>
        /// <param name="source">Query não materializada sobre a qual o filtro será aplicado.</param>
        /// <param name="expressions">Lista de expressões booleanas a serem combinadas com OR.</param>
        /// <param name="parameter">Parâmetro da expressão lambda (<c>x =></c>) compartilhado entre os predicados.</param>
        /// <returns>A query com o predicado OR aplicado, ou a query original em caso de lista vazia ou exceção.</returns>
        private static IQueryable<T> BuildWhereOrQuery<T>(this IQueryable<T> source, IEnumerable<Expression> expressions, ParameterExpression parameter)
        {
            try
            {
                if (expressions != null && expressions.Any())
                {
                    Expression predicate = expressions.FirstOrDefault();

                    var list = expressions.ToList();
                    list.Remove(predicate);
                    foreach (var expression in list)
                        predicate = Expression.Or(predicate, expression);

                    source = source.InvokeQueryBuilder(predicate, parameter);
                }
            }
            catch
            {

            }

            return source;
        }

        /// <summary>
        /// Constrói um predicado para uma única propriedade e valor, e o aplica à query como uma
        /// cláusula Where AND via <see cref="InvokeQueryBuilder{T}"/>.
        /// Utilizado para aplicar filtros individuais de coluna.
        /// </summary>
        /// <typeparam name="T">Tipo dos elementos da query.</typeparam>
        /// <param name="source">Query não materializada sobre a qual o filtro será aplicado.</param>
        /// <param name="property">Metadados da propriedade a ser filtrada via reflexão.</param>
        /// <param name="value">Valor em string a ser utilizado como critério de filtro.</param>
        /// <returns>A query com o filtro AND aplicado, ou a query original em caso de exceção.</returns>
        private static IQueryable<T> BuildWhereAndQuery<T>(this IQueryable<T> source, PropertyInfo property, string value)
        {
            try
            {
                ParameterExpression parameter = Expression.Parameter(typeof(T), Constants.X);
                Expression selector = Expression.PropertyOrField(parameter, property.Name);
                Expression predicate = selector.BuildPredicate(property, value);

                source = source.InvokeQueryBuilder(predicate, parameter);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
            }

            return source;
        }

        /// <summary>
        /// Constrói uma expressão de predicado para filtrar uma propriedade pelo valor fornecido.
        /// Para propriedades do tipo <see langword="string"/>, gera uma chamada ao método <c>String.Contains</c>.
        /// Para outros tipos, tenta converter o valor via <see cref="TypeDescriptor"/> e gera uma comparação por igualdade.
        /// </summary>
        /// <param name="selector">Expressão que acessa a propriedade no objeto (ex.: <c>x.Name</c>).</param>
        /// <param name="property">Metadados da propriedade, utilizado para identificar o tipo.</param>
        /// <param name="queryValue">Valor em string a ser comparado ou buscado.</param>
        /// <returns>
        /// Uma expressão de predicado booleana, ou <see langword="null"/> se não for possível construir o predicado
        /// (ex.: falha na conversão do tipo).
        /// </returns>
        private static Expression BuildPredicate(this Expression selector, PropertyInfo property, string queryValue)
        {
            if (property.PropertyType == typeof(string))
            {
                Expression selectorValue = Expression.Constant(queryValue);
                var containsMethod = typeof(string).GetMethod(Constants.Contains, 0, new Type[] { typeof(string) });
                return Expression.Call(selector, containsMethod, new Expression[] { selectorValue });
            }
            else
                return TryConvertQueryValue(property, selector, queryValue);
        }

        /// <summary>
        /// Tenta converter um valor em string para o tipo da propriedade informada e constrói
        /// uma expressão de igualdade entre o seletor da propriedade e o valor convertido.
        /// Utiliza <see cref="TypeDescriptor.GetConverter(Type)"/> para a conversão.
        /// </summary>
        /// <param name="property">Metadados da propriedade cujo tipo será usado na conversão.</param>
        /// <param name="selector">Expressão que acessa a propriedade no objeto.</param>
        /// <param name="queryValue">Valor em string a ser convertido e comparado.</param>
        /// <returns>
        /// Uma expressão de igualdade (<c>x.Prop == value</c>), ou <see langword="null"/> se a conversão falhar
        /// ou se não houver conversor disponível para o tipo.
        /// </returns>
        private static Expression TryConvertQueryValue(PropertyInfo property, Expression selector, string queryValue)
        {
            var converter = TypeDescriptor.GetConverter(property.PropertyType);
            try
            {
                if (converter != null)
                {
                    var convertedValue = converter.ConvertFromString(queryValue);
                    Expression selectorValue = Expression.Constant(convertedValue);
                    return Expression.Equal(selector, Expression.Convert(selectorValue, property.PropertyType));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);
            }
            return null;
        }

    }
}
