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
            Console.WriteLine("Не удалось получить токен, программа завершает работу");
            return;
        }

        while (true)
        {
            Console.Write("Введите описание изображения (например: закат на море): ");
            string UserInput = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(UserInput))
                continue;

            // Ключевое исправление: принудительное добавление команды "Нарисуй"
            string Prompt = $"Нарисуй {UserInput}";

            string FileId = await GenerateImage(Token, Prompt);

            if (FileId != null)
            {
                string ImagePath = await DownloadImage(Token, FileId);

                if (ImagePath != null)
                {
                    WallpaperSetter.SetWallpaper(ImagePath);
                }
                else
                {
                    Console.WriteLine("Не удалось скачать изображение");
                }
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

    /// <summary>
    /// Метод скачивания изображения по его ID и сохранения на диск
    /// </summary>
    /// <param name="token">Токен пользователя</param>
    /// <param name="fileId">ID сгенерированного файла</param>
    /// <param name="saveDirectory">Папка для сохранения (по умолчанию — папка с программой)</param>
    /// <returns>Полный путь к сохраненному файлу или null при ошибке</returns>
    public static async Task<string> DownloadImage(string token, string fileId, string saveDirectory = "")
    {
        string savedFilePath = null;
        string FileUrl = $"https://gigachat.devices.sberbank.ru/api/v1/files/{fileId}/content";

        using (HttpClientHandler Handler = new HttpClientHandler())
        {
            Handler.ServerCertificateCustomValidationCallback = (message, cert, chain, sslPolicyErrors) => true;

            using (HttpClient Client = new HttpClient(Handler))
            {
                HttpRequestMessage FileRequest = new HttpRequestMessage(HttpMethod.Get, FileUrl);
                FileRequest.Headers.Add("Accept", "application/jpg");
                FileRequest.Headers.Add("Authorization", $"Bearer {token}");

                HttpResponseMessage FileResponse = await Client.SendAsync(FileRequest);

                if (FileResponse.IsSuccessStatusCode)
                {
                    byte[] imageBytes = await FileResponse.Content.ReadAsByteArrayAsync();

                    string fileName = $"gigachat_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";
                    string targetFolder = string.IsNullOrEmpty(saveDirectory) ? AppDomain.CurrentDomain.BaseDirectory : saveDirectory;

                    Directory.CreateDirectory(targetFolder);
                    savedFilePath = Path.Combine(targetFolder, fileName);

                    await File.WriteAllBytesAsync(savedFilePath, imageBytes);
                }
            }
        }

        return savedFilePath;
    }

}