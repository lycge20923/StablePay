using Nethereum.Web3;
using Nethereum.Hex.HexTypes;

class Program
{
    // 區塊鏈本質是分散式資料庫，儲存在成千上萬的電腦(Node)
    // RPC: 這個網址即用來跟區塊鏈世界溝通，向特定節點發送請求（Request），以讀取帳本數據或傳送交易
    // Web3: Web 3.0，支付不必再透過第三方，用網路基本功能讀取
    private static readonly string RpcUrl = "https://ethereum-sepolia.publicnode.com";
    private static readonly Web3 _web3 = new Web3(RpcUrl);

    static async Task Main(string[] args)
    {
        // 模擬：使用者在你的購物網站下單了
        string userWallet = "0x57428828aa571Fa1E52B3aABec5F58de5729Cbb7"; // 換成你的 MetaMask 地址
        decimal expectedAmount = 0.001m;    // 預期收到的金額 (ETH)

        Console.WriteLine($"收到新訂單！等待用戶 {userWallet} 支付 {expectedAmount} ETH...");

        // 開啟一個背景任務去監控這筆訂單 (不會阻塞主程式)
        var monitorTask = MonitorPaymentAsync(userWallet, expectedAmount);

        // 這裡可以繼續處理其他訂單或邏輯...
        Console.WriteLine("後端繼續處理其他商務邏輯中...");

        await monitorTask; // 等待監控結果
    }

    private static async Task MonitorPaymentAsync(string walletAddress, decimal amount)
    {
        // SendRequestAsync: 抓取最新區塊編號
        var lastBlock = await _web3.Eth.Blocks.GetBlockNumber.SendRequestAsync();
        bool isPaid = false;

        while (!isPaid)
        {
            try
            {
                var currentBlock = await _web3.Eth.Blocks.GetBlockNumber.SendRequestAsync();
                if (currentBlock.Value > lastBlock.Value) // 代表有更新
                {
                    // 抓取區塊內容(以太坊使用的是16進位)
                    var block = await _web3.Eth.Blocks.GetBlockWithTransactionsByNumber.SendRequestAsync(new HexBigInteger(currentBlock));
                    
                    // 每個block裡會有Gas Limit，決定該block會存多少交易
                    foreach (var tx in block.Transactions) 
                    {
                        // 檢查收款人是否正確，tx.To: 收款人錢包位置
                        // tx.To後面加?，是確保tx.To是null時不再執行.ToLower()，避免報錯
                        if (tx.To?.ToLower() == walletAddress.ToLower())
                        {
                            var actualAmount = Web3.Convert.FromWei(tx.Value); //轉換單位，1ETH = 10^18 Wei
                            if (actualAmount >= amount)
                            {
                                Console.WriteLine("\n✅ [系統通知] 偵測到付款入帳！");
                                Console.WriteLine($"🔗 交易雜湊: {tx.TransactionHash}");
                                Console.WriteLine($"💰 收到金額: {actualAmount} ETH");
                                
                                // 這裡就是你之後要寫「更新資料庫」或「發送出貨通知」的地方
                                UpdateDatabaseStatus(tx.TransactionHash);
                                isPaid = true;
                                break;
                            }
                        }
                    }
                    lastBlock = currentBlock;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"監控發生異常: {ex.Message}");
            }

            await Task.Delay(3000); // 每 3 秒掃描一次區塊
        }
    }

    private static void UpdateDatabaseStatus(string txHash)
    {
        Console.WriteLine($"🗄️  資料庫已更新：訂單狀態改為「已付款」，關聯交易: {txHash}");
    }
}