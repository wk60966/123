using System.IO;
using System.Security.Cryptography;

namespace NovogodniyRabochiyStol.Services;

public static class ResourceCheck
{
    private static readonly Dictionary<string, string> Expected = new()
    {
        ["NovogodniyRabochiyStol.Assets.Scenes.classic.background.jpg"] = "EC496FC4440B389DE20B71F015F88A047663130D17AAF857ED0496DBAF882780",
        ["NovogodniyRabochiyStol.Assets.Scenes.classic.dish.png"] = "CD4E4718B00CC6DF9BDD7B7ADB2A8B8A2F491604BD487250C36B149DBF7F987B",
        ["NovogodniyRabochiyStol.Assets.Scenes.classic.scene.json"] = "3EA5CDD1E5EAC42FF16211329555E98DE23EA8427AF17BC3435F5EE438469A72",
        ["NovogodniyRabochiyStol.Assets.Scenes.winter.background.jpg"] = "72053C0C2722BD6E0F5DC5EFC616BA57209917CD567D123EEB324114B40AB4DD",
        ["NovogodniyRabochiyStol.Assets.Scenes.winter.dish.png"] = "47C8F775FF3B72E5A386C3787B9B8BDE8F5861CAC5966060FE9AB7D7D99B28F1",
        ["NovogodniyRabochiyStol.Assets.Scenes.winter.scene.json"] = "41046528EF5D36031EEF0CF067CD6F822802CC53A6DB1673865B98A637AA8399",
        ["NovogodniyRabochiyStol.Assets.Scenes.royal.scene.json"] = "DDE7D754CA8028C42DAEE98F74D24040092FF110AE2148236BF8CDC1E381C0C6",
        ["NovogodniyRabochiyStol.Assets.Scenes.royal.background.png"] = "05C2E9CBA4D8F0B3CFED68D2358E8661C9D026212D004E87B6B55CC8EB887B43",
        ["NovogodniyRabochiyStol.Assets.Scenes.alpine.scene.json"] = "110AD7AA67C2B436D42EC8FFB0D0EA95DEC5507FA438CA5D20290258D09DC83F",
        ["NovogodniyRabochiyStol.Assets.Scenes.alpine.background.png"] = "C59BEADD8582035A2A142D2E8410CC658737392CAED957EDC3847037C7F34D3A",
        ["NovogodniyRabochiyStol.Assets.Scenes.polar.scene.json"] = "4E16FD6401CFBA8CB9EBDACE51990481C4CAF62A441E6B3104B172B8848639D3",
        ["NovogodniyRabochiyStol.Assets.Scenes.polar.background.png"] = "37B2015585DEA1CD79F470E90F2B1F87A0E1A6970FECF21CFBF53DD8DC5EBCCA",
        ["NovogodniyRabochiyStol.Assets.Scenes.moscow.scene.json"] = "72576C084893222BD50C53CF7D388F8670CC844A6DCB3CD5AA5DF629020B64BD",
        ["NovogodniyRabochiyStol.Assets.Scenes.moscow.background.png"] = "B904616CD968107DE5217756D9F9E5512AF3CABD2279491A55EF8D38F1EF439E",
        ["NovogodniyRabochiyStol.Assets.Scenes.pearl.scene.json"] = "16386B113C65F0D5EE1993CC1139A691826E0836292014EE7553CD36E0FAAC61",
        ["NovogodniyRabochiyStol.Assets.Scenes.pearl.background.png"] = "09A7EA8652F6442525847A5588C89A90C3B4006EB29CC8616A4916353B4450D3",
        ["NovogodniyRabochiyStol.Assets.Scenes.retro.scene.json"] = "3ADF489E913DA7F4148399077114FBE23C124694235377CFFD39010A8441AB7B",
        ["NovogodniyRabochiyStol.Assets.Scenes.retro.background.png"] = "6876DD66700CB518D00E8B89CD66AA775E7D6679C6411140BBBCD61A4304A4D6",
        ["Winter.Color.hlsl"] = "B2B466888DF46E793F89FA4B5DBB09A403F91B0803A1AC82E52547CDB2897010",
        ["Winter.Sounds.ambient.wav"] = "17C5743B651E1B8CB6862CA67C6C67374E8BF4997DAF446B4DF65D23D91CDC84",
        ["Winter.Sounds.apply.wav"] = "9831B0B2D7A06DA5EBAB96955F3454B0C9F612C09EEDB4BE5EF5788F48DF9E95",
        ["Winter.Sounds.bells.wav"] = "F54283EB699968DA3241BDDC3EE5E54E2DD390AEEF7C34F3A17E60665FDA33B4",
        ["Winter.Sounds.click.wav"] = "2E588C7E486506659F80B664B541AFE95386896426BF4D37FF4014F961C15EA1",
        ["Winter.Sounds.newyear.wav"] = "63463EE7EDA75A95878471B106D48219906C58C6D5785E6E895FD263B77A899A",
        ["Winter.Sounds.restore.wav"] = "ED602B2F6264F3F9D2A7C39ADCFF88F738687E7216E353668F44B32965D7271E",
    };

    public static int Verify()
    {
        foreach (var (name, hash) in Expected)
        {
            using var stream = typeof(ResourceCheck).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidDataException("Нет ресурса " + name);
            if (Convert.ToHexString(SHA256.HashData(stream)) != hash)
                throw new InvalidDataException("Неверная контрольная сумма " + name);
        }
        return Expected.Count;
    }
}
