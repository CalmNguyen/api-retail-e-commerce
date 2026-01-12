using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using retail_e_commerce.DTOs.Logs;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Text;

namespace retail_e_commerce.Common
{
    public class GatewayHelperConnect
    {
        private const int TRY_COUNT_MAX_DEFAULT = 1;

        private readonly IHttpClientFactory _httpFactory;

        public GatewayHelperConnect(IHttpClientFactory httpFactory)
        {
            _httpFactory = httpFactory;
        }

        protected virtual async Task<Tuple<List<TLog>, TResponse>> CallApiAsync<TRequest, TLog, TResponse>(string method, TRequest request, string actionUrl, string baseUrl, string transactionId = "", int tryCountMax = TRY_COUNT_MAX_DEFAULT, List<string> ignores = null, bool skipNull = false) where TLog : LogRequestBase, new()
        {
            var resultTuple = await SendAsync<TResponse, TLog, TRequest>(
                method,
                actionUrl,
                baseUrl,
                request,
                transactionId,
                tryCountMax,
                ignores,
                skipNull
            );

            return resultTuple;
        }
        private async Task<Tuple<List<TLog>, TResponse>> SendAsync<TResponse, TLog, TRequest>(
            string method,
            string urlAction,
            string baseUrl,
            TRequest model,
            string transactionId,
            int tryCountMax = TRY_COUNT_MAX_DEFAULT,
            List<string> ignores = null,
            bool skipNull = false) where TLog : LogRequestBase, new()
        {
            var result = default(TResponse);
            var listResultLog = new List<TLog>();
            for (int i = 0; i < tryCountMax; i++)
            {
                var resultTuple = default(Tuple<string, string, HttpStatusCode?, TimeSpan>);
                try
                {
                    switch (method.ToUpper())
                    {
                        case "GET":
                            resultTuple = await getAsync(urlAction, model, ignores, baseUrl, skipNull);
                            break;

                        case "POST":
                            resultTuple = await postAsync(urlAction, model, ignores, baseUrl, skipNull);
                            break;
                        default:
                            break;
                    }

                    AddToListLog(listResultLog, transactionId, resultTuple);

                    if (resultTuple != null)
                    {
                        string strResponse = resultTuple.Item2;
                        if (!string.IsNullOrEmpty(strResponse) && IsSuccessfulStatusCode(resultTuple.Item3))
                        {
                            var settings = new JsonSerializerSettings
                            {
                                Converters = new List<JsonConverter> { new DecimalNullToZeroConverter() },
                                NullValueHandling = NullValueHandling.Ignore
                            };

                            result = JsonConvert.DeserializeObject<TResponse>(strResponse, settings);
                            return new Tuple<List<TLog>, TResponse>(listResultLog, result);
                        }
                    }
                }
                catch (Exception ex)
                {
                    listResultLog.Add(new TLog
                    {
                        TransactionId = transactionId,
                        RequestData = resultTuple?.Item1,
                        ResponseData = resultTuple?.Item2,
                        ResponseCode = (int)resultTuple?.Item3,
                        Message = ex.Message,
                        Duration = resultTuple?.Item4 ?? TimeSpan.Zero
                    });
                }

                if (IsRetryAllowed(resultTuple?.Item3))
                    break;
            }
            return new Tuple<List<TLog>, TResponse>(listResultLog, result);
        }
        protected virtual void AddToListLog<TLog>(List<TLog> listResultLog,
                                          string transactionId,
                                          Tuple<string, string, HttpStatusCode?, TimeSpan> resultTuple) where TLog : LogRequestBase, new()
        {
            listResultLog.Add(new TLog
            {
                TransactionId = transactionId,
                RequestData = resultTuple?.Item1,
                ResponseData = resultTuple?.Item2,
                ResponseCode = (int)resultTuple?.Item3,
                Message = resultTuple?.Item3?.ToString(),
                Duration = resultTuple?.Item4 ?? TimeSpan.Zero
            });
        }
        protected virtual bool IsSuccessfulStatusCode(HttpStatusCode? statusCode)
        {
            return statusCode == HttpStatusCode.OK;
        }
        protected virtual bool IsRetryAllowed(HttpStatusCode? statusCode)
        {
            return statusCode == HttpStatusCode.Unauthorized;
        }
        private void addLanguage(HttpClient client)
        {
            // var language = _languageService.GetCurrentLanguage();
            // client.DefaultRequestHeaders.TryAddWithoutValidation("Pn-Client-Language", language);
        }

        protected virtual void BuildHeader(HttpClient client)
        {
            // Override ở class con hoặc add token, x-api-key ở đây
            // client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        private HttpClient CreateClient(string? baseUrl = null)
        {
            var handler = new HttpClientHandler
            {
                // BỎ QUA MỌI LỖI SSL (CHỈ NÊN DÙNG Ở DEV)
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            };

            var client = new HttpClient(handler);

            if (!string.IsNullOrWhiteSpace("https://gutendex.com/"))
                client.BaseAddress = new Uri("https://gutendex.com/");

            addLanguage(client);
            BuildHeader(client);

            return client;
        }
        //private HttpClient CreateClient(string? baseUrl = null)
        //{
        //    var handler = new HttpClientHandler
        //    {
        //        // Bỏ qua mọi lỗi chứng chỉ SSL
        //        ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        //    };
        //    // Nếu có named client:
        //    var client = _httpFactory.CreateClient(baseUrl);

        //    if (!string.IsNullOrWhiteSpace(baseUrl))
        //    {
        //        // Không set lại nếu đã có BaseAddress chung
        //        if (client.BaseAddress == null)
        //        {
        //            client.BaseAddress = new Uri(baseUrl);
        //        }
        //    }

        //    addLanguage(client);
        //    BuildHeader(client);

        //    return client;
        //}

        private async Task<Tuple<string, string, HttpStatusCode?, TimeSpan>> postAsync<TParams>(
            string urlAction,
            TParams model,
            List<string>? ignores = null,
            string baseUrl = "",
            bool skipNull = false)
        {
            using var client = CreateClient(baseUrl);

            var strRequest = GetContentJsonModel(model, ignores, skipNull);
            var data = new StringContent(strRequest, Encoding.UTF8, "application/json");

            var sw = Stopwatch.StartNew();
            var response = await client.PostAsync(urlAction, data);
            sw.Stop();

            string? strResponse = null;
            if (response != null && response.Content != null)
            {
                strResponse = await response.Content.ReadAsStringAsync();
            }

            return new Tuple<string, string, HttpStatusCode?, TimeSpan>(
                strRequest,
                strResponse,
                response?.StatusCode,
                sw.Elapsed
            );
        }

        private async Task<Tuple<string, string, HttpStatusCode?, TimeSpan>> getAsync<TParams>(
            string urlAction,
            TParams model,
            List<string>? ignores = null,
            string baseUrl = "",
            bool skipNull = false)
        {
            try
            {
                using var client = CreateClient(baseUrl);

                var query = GetQueryString(model);
                var url = string.IsNullOrEmpty(query)
                    ? urlAction
                    : $"{urlAction}?{query}";

                var sw = Stopwatch.StartNew();
                var response = await client.GetAsync(url);
                sw.Stop();

                string? strResponse = null;
                if (response != null && response.Content != null)
                {
                    strResponse = await response.Content.ReadAsStringAsync();
                }

                return new Tuple<string, string, HttpStatusCode?, TimeSpan>(
                    query,
                    strResponse,
                    response?.StatusCode,
                    sw.Elapsed
                );
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        private string GetQueryString(object obj)
        {
            if (obj == null) return "";

            var properties = from p in obj.GetType().GetProperties()
                             let value = p.GetValue(obj, null)
                             where value != null
                             select p.Name + "=" + WebUtility.UrlEncode(value.ToString());

            return string.Join("&", properties.ToArray());
        }

        private string GetContentJsonModel<TParams>(TParams model, List<string>? ignores, bool skipNull)
        {
            if (model == null) return string.Empty;

            if (ignores != null && ignores.Any())
            {
                var jsonRequestResolver = new PropertyRenameAndIgnoreSerializerContractResolver();
                ignores.ForEach(ignor =>
                {
                    jsonRequestResolver.IgnoreProperty(typeof(TParams), ignor);
                });

                var serializerRequestSettings = new JsonSerializerSettings
                {
                    ContractResolver = jsonRequestResolver
                };
                return JsonConvert.SerializeObject(model, serializerRequestSettings);
            }

            if (skipNull)
            {
                return JsonConvert.SerializeObject(
                    model,
                    Formatting.None,
                    new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    });
            }

            return JsonConvert.SerializeObject(model);
        }
    }
    public class DecimalNullToZeroConverter : JsonConverter
    {
        public override bool CanConvert(Type objectType)
        {
            return objectType == typeof(decimal) || objectType == typeof(decimal?);
        }

        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                return 0m; // null → 0
            }

            try
            {
                return Convert.ToDecimal(reader.Value);
            }
            catch
            {
                return 0m; // nếu parse lỗi cũng về 0
            }
        }

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            writer.WriteValue(value);
        }
    }
    public class PropertyRenameAndIgnoreSerializerContractResolver : DefaultContractResolver
    {
        private readonly Dictionary<Type, HashSet<string>> _ignores;
        private readonly Dictionary<Type, Dictionary<string, string>> _renames;

        public PropertyRenameAndIgnoreSerializerContractResolver()
        {
            _ignores = new Dictionary<Type, HashSet<string>>();
            _renames = new Dictionary<Type, Dictionary<string, string>>();
        }

        public void IgnoreProperty(Type type, params string[] jsonPropertyNames)
        {
            if (!_ignores.ContainsKey(type))
                _ignores[type] = new HashSet<string>();

            foreach (var prop in jsonPropertyNames)
                _ignores[type].Add(prop);
        }

        public void RenameProperty(Type type, string propertyName, string newJsonPropertyName)
        {
            if (!_renames.ContainsKey(type))
                _renames[type] = new Dictionary<string, string>();

            _renames[type][propertyName] = newJsonPropertyName;
        }

        protected override JsonProperty CreateProperty(MemberInfo member, MemberSerialization memberSerialization)
        {
            var property = base.CreateProperty(member, memberSerialization);

            if (IsIgnored(property.DeclaringType, property.PropertyName))
            {
                property.ShouldSerialize = i => false;
                property.Ignored = true;
            }

            if (IsRenamed(property.DeclaringType, property.PropertyName, out var newJsonPropertyName))
                property.PropertyName = newJsonPropertyName;

            return property;
        }

        private bool IsIgnored(Type type, string jsonPropertyName)
        {
            if (!_ignores.ContainsKey(type))
                return false;

            return _ignores[type].Contains(jsonPropertyName);
        }

        private bool IsRenamed(Type type, string jsonPropertyName, out string newJsonPropertyName)
        {
            Dictionary<string, string> renames;

            if (!_renames.TryGetValue(type, out renames) || !renames.TryGetValue(jsonPropertyName, out newJsonPropertyName))
            {
                newJsonPropertyName = null;
                return false;
            }

            return true;
        }
    }

}
