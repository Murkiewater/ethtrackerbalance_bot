using System.Net.Http;
using System.Text.Json;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

class Program {

        private static readonly HttpClient Http = new HttpClient();
        private const string EtherscanApiKey = "3FYCZZS2ASZKVWEET77IPV8M6HMS4TRVAH";
        
    async static Task Main() {
        
        var bot_client = new TelegramBotClient("8052584299:AAHZgfj1-DLig7FHveOe3y1DniuxSyFU15c");
        
        bot_client.StartReceiving(
            HandleUpdateAsync,
            HandleErrorAsync);

        var me = await bot_client.GetMeAsync();
            
        Console.WriteLine($"бот @{me.Username} запущен");
        Console.ReadLine();
    }

    async static Task HandleUpdateAsync(ITelegramBotClient bot_client, Update update, CancellationToken token) {
        
        if (update.Type != UpdateType.Message || update.Message!.Text is null) return;

        var message = update.Message;
        var text = message.Text.Trim();

        Console.WriteLine($"[{message.Chat.Id}] {text}");

        if (message.Text.ToLower().Contains("/start")) { // старт
            var helpText =
            "привет! я крипто-трекер.\n\n" +
            "отправь мне ETH-адрес в формате 0x..., а я покажу его баланс.\n\n" +
            "например:\n" +
            "`0xde0B295669a9FD93d5F28D9Ec85E40f4cb697BAe`";

            await bot_client.SendTextMessageAsync(message.Chat.Id, helpText);
            return;
        }
        if (IsEthAddress(text)) {

            var balance = await GetEthBalanceAsync(text);  // тут достается балик из апишки эфирскана

            await bot_client.SendTextMessageAsync(message.Chat.Id, "проверяю баланс, подожди секунду...");

            await bot_client.SendTextMessageAsync(message.Chat.Id, $"адрес:`{text}`\n\n Баланс: {balance:F6} ETH");

            return;
        } else {
            await bot_client.SendTextMessageAsync(message.Chat.Id, "ошибка, отправь мне адрес EVM-формата (начинается с 0х...)");
            return;
            
        }
    }

    static Task HandleErrorAsync(ITelegramBotClient bot, Exception ex, CancellationToken token) {
        Console.WriteLine($"Error: {ex.Message}");
        return Task.CompletedTask;
    }

    private static bool IsEthAddress(string address){
        if (!address.StartsWith("0x") || address.Length != 42)
            return false;

        for (int i = 2; i < address.Length; i++)
        {
            char c = address[i];
            bool isHex = (c >= '0' && c <= '9') ||
                         (c >= 'a' && c <= 'f') ||
                         (c >= 'A' && c <= 'F');
            if (!isHex) return false;
        }

        return true;
    }

    async private static Task<decimal> GetEthBalanceAsync(string address) {
        var url = $"https://api.etherscan.io/v2/api?chainid=1&module=account&action=balance&address={address}&tag=latest&apikey={EtherscanApiKey}";
        var response = await Http.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        Console.WriteLine("Etherscan response: " + json); // если будет ошибка апишки - выплюнет джейсон по статусом и ошибкой

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var status = root.GetProperty("status").GetString();
        var message = root.GetProperty("message").GetString();
        var resultStr = root.GetProperty("result").GetString() ?? "";

        if (status != "1")
            throw new Exception($"etherscan error: {message}. details: {resultStr}");

        if (!decimal.TryParse(resultStr, out var wei))
            throw new Exception("cannot parse balance from Etherscan");

        const decimal weiInEth = 1_000_000_000_000_000_000m;
        var eth = wei / weiInEth;

        return eth;
    }
}

