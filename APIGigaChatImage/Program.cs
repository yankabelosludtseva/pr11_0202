using APIGigaChat.Models.Response;
using APIGigaChat.Models;
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;
internal class Program
{
    static string ClientId = "01a21b40-f2c5-7710-9d6f-2deb85058a68";
    static string AutorizationKey = "MDFhMjFiNDAtZjJjNS03NzEwLTlkNmYtMmRlYjg1MDU4YTY4OmYxNWJkZDczLTk2ZTMtNDk1MS1hYjE1LWNlYTlkZDYzMGMzMg==";

    /// <summary>
    /// Метод получения токена пользователя
    /// </summary>
    /// <param name="RqUID">Клиент ID</param>
    /// <param name="Bearer">Ключ авторизации</param>
    /// <returns>Токен для выполнения запросов</returns>
    public static async Task<string> GetToken(string rqUID, string bearer)
    {
        string ReturnToken = null;
        string Url = "https://ngw.devices.sberbank.ru:9443/api/v2/oauth";

        using (HttpClientHandler Handler = new HttpClientHandler())
        {
            Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

            using (HttpClient Clien = new HttpClient(Handler))
            {
                HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Post, Url);

                Request.Headers.Add("Accept", "application/json");
                Request.Headers.Add("RqUID", rqUID);
                Request.Headers.Add("Authorization", $"Bearer {bearer}");

                var Data = new List<KeyValuePair<string, string>> {
                new KeyValuePair<string, string>("scope", "GIGACHAT_API_PERS")
            };

                Request.Content = new FormUrlEncodedContent(Data);

                HttpResponseMessage Response = await Clien.SendAsync(Request);

                if (Response.IsSuccessStatusCode)
                {
                    string ResponseContent = await Response.Content.ReadAsStringAsync();

                    ResponseToken Token = JsonConvert.DeserializeObject<ResponseToken>(ResponseContent);

                    ReturnToken = Token.access_token;
                }
            }
        }
        return ReturnToken;
    }

    static async Task Main(string[] args)
    {
        string Token = await GetToken(ClientId, AutorizationKey);

        if (Token == null)
        {
            Console.WriteLine("Не удалось получить токен");
            return;
        }

        while (true)
        {
            Console.Write("Промпт: ");
            string Prompt = Console.ReadLine();

            string ImagePath = await GenerateImage(Token, Prompt);

            if (ImagePath != null)
            {
                Console.WriteLine("Изображение сохранено: " + ImagePath);

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = ImagePath,
                    UseShellExecute = true
                });
            }
            else
            {
                Console.WriteLine("Не удалось сгенерировать изображение");
            }
        }
    }

    /// <summary>
    /// Метод генерации изображения и получения его ID
    /// </summary>
    /// <param name="token">Токен пользователя</param>
    /// <param name="prompt">Промпт для генерации изображения</param>
    /// <returns>ID сгенерированного файла (file_id) или null при ошибке</returns>
    public static async Task<string> GenerateImage(string token, string prompt)
    {
        string fileId = null;
        string Url = "https://gigachat.devices.sberbank.ru/api/v1/chat/completions";

        using (HttpClientHandler Handler = new HttpClientHandler())
        {
            Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

            using (HttpClient Client = new HttpClient(Handler))
            {
                HttpRequestMessage Request = new HttpRequestMessage(HttpMethod.Post, Url);
                Request.Headers.Add("Accept", "application/json");
                Request.Headers.Add("Authorization", $"Bearer {token}");

                Request DataRequest = new Request()
                {
                    model = "GigaChat",
                    stream = false,
                    repetition_penalty = 1,
                    function_call = "auto",
                    messages = new List<Request.Message>()
                {
                    new Request.Message()
                    {
                        role = "user",
                        content = prompt
                    }
                }
                };

                string JsonContent = JsonConvert.SerializeObject(DataRequest, new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore
                });
                Request.Content = new StringContent(JsonContent, Encoding.UTF8, "application/json");

                HttpResponseMessage Response = await Client.SendAsync(Request);

                if (Response.IsSuccessStatusCode)
                {
                    string ResponseContent = await Response.Content.ReadAsStringAsync();
                    ResponseMessage responseMessage = JsonConvert.DeserializeObject<ResponseMessage>(ResponseContent);

                    string content = responseMessage?.choices?[0]?.message?.content;

                    if (!string.IsNullOrEmpty(content))
                    {
                        Match match = Regex.Match(content, "<img[^>]+src=\"([^\"]+)\"");
                        if (match.Success)
                        {
                            fileId = match.Groups[1].Value;
                        }
                    }
                }
            }
        }

        return fileId;
    }

}