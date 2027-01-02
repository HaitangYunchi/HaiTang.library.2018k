/*----------------------------------------------------------------
 * 版权所有 (c) 2025 HaiTangYunchi  保留所有权利
 * CLR版本：4.0.30319.42000
 * 公司名称：HaiTangYunchi
 * 命名空间：HaiTang.library.bilibili
 * 唯一标识：c7d269ac-da42-46f9-80ea-9d36276eb719
 * 文件名：UserInfo
 * 
 * 创建者：海棠云螭
 * 电子邮箱：haitangyunchi@126.com
 * 创建时间：2025/9/30 0:19:51
 * 版本：V1.0.0
 * 描述：
 *
 * ----------------------------------------------------------------
 * 修改人：
 * 时间：
 * 修改说明：
 *
 * 版本：V1.0.1
 *----------------------------------------------------------------*/


using System.Text.Json;
using System.Text.Json.Serialization;

namespace HaiTang.Library.Api2018k.Bilibili
{
    /// <summary>
    /// 用户信息模型
    /// </summary>
    public class BlibiliUserInfo
    {
        /// <summary>B 站用户 ID（mid）。</summary>
        [JsonPropertyName("mid")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long Mid { get; set; }

        /// <summary>用户昵称。</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>性别，取值为 B 站返回的原始文本（男/女/保密）。</summary>
        [JsonPropertyName("sex")]
        public string Sex { get; set; } = string.Empty;

        /// <summary>头像图片地址。</summary>
        [JsonPropertyName("face")]
        public string Face { get; set; } = string.Empty;

        /// <summary>个性签名。</summary>
        [JsonPropertyName("sign")]
        public string Sign { get; set; } = string.Empty;

        /// <summary>当前等级（0-6）。</summary>
        [JsonPropertyName("level")]
        public int Level { get; set; }

        /// <summary>关注数。</summary>
        [JsonPropertyName("following")]
        public long Following { get; set; }

        /// <summary>粉丝数。</summary>
        [JsonPropertyName("follower")]
        public long Follower { get; set; }

        /// <summary>生日，经 <see cref="BirthdayConverter"/> 归一化为文本（未设置时为「未设置」）。</summary>
        [JsonPropertyName("birthday")]
        [JsonConverter(typeof(BirthdayConverter))]
        public string Birthday { get; set; } = string.Empty;

        /// <summary>硬币数（B 站返回可能是字符串，已允许从字符串读取）。</summary>
        [JsonPropertyName("coins")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public decimal Coins { get; set; }

        /// <summary>大会员信息。</summary>
        [JsonPropertyName("vip")]
        public VipInfo Vip { get; set; } = new VipInfo();
    }

    /// <summary>
    /// 生日字段转换器 - 处理多种可能的生日格式
    /// </summary>
    public class BirthdayConverter : JsonConverter<string>
    {
        /// <summary>
        /// 读取生日字段，兼容字符串、数字（0 视为未设置）与 null 三种形态。
        /// </summary>
        /// <param name="reader">JSON 读取器，当前位置为该字段值。</param>
        /// <param name="typeToConvert">目标类型（string）。</param>
        /// <param name="options">当前序列化选项。</param>
        /// <returns>归一化后的生日文本；无法解析时返回「未知」。</returns>
        public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            try
            {
                switch (reader.TokenType)
                {
                    case JsonTokenType.String:
                        return reader.GetString() ?? string.Empty;
                    case JsonTokenType.Number:
                        if (reader.TryGetInt32(out int intValue))
                        {
                            // 如果生日是数字，可能是时间戳或特殊值
                            return intValue == 0 ? "未设置" : intValue.ToString();
                        }
                        if (reader.TryGetInt64(out long longValue))
                        {
                            return longValue == 0 ? "未设置" : longValue.ToString();
                        }
                        return reader.GetDecimal().ToString();
                    case JsonTokenType.Null:
                        return "未设置";
                    default:
                        return string.Empty;
                }
            }
            catch
            {
                return "未知";
            }
        }

        /// <summary>
        /// 将生日文本按原样写回 JSON。
        /// </summary>
        /// <param name="writer">目标 JSON 写入器。</param>
        /// <param name="value">生日文本。</param>
        /// <param name="options">当前序列化选项。</param>
        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value);
        }
    }

    /// <summary>
    /// VIP信息模型
    /// </summary>
    public class VipInfo
    {
        /// <summary>大会员类型：0 非大会员、1 月度、2 年度。</summary>
        [JsonPropertyName("type")]
        public int Type { get; set; }

        /// <summary>大会员状态：1 生效、0 未生效。</summary>
        [JsonPropertyName("status")]
        public int Status { get; set; }

        /// <summary>大会员标签信息。</summary>
        [JsonPropertyName("label")]
        public VipLabel Label { get; set; } = new VipLabel();

        /// <summary>是否处于大会员有效状态（由 <see cref="Status"/> 派生，不参与序列化）。</summary>
        [JsonIgnore]
        public bool VipStatus => Status == 1;

        /// <summary>大会员类型的中文描述（由 <see cref="Type"/> 派生，不参与序列化）。</summary>
        [JsonIgnore]
        public string VipType => Type == 2 ? "年度大会员" : Type == 1 ? "月度大会员" : "非大会员";
    }

    /// <summary>
    /// VIP标签模型
    /// </summary>
    public class VipLabel
    {
        /// <summary>大会员标签文本，例如「年度大会员」。</summary>
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
    }

    /// <summary>
    /// 用户统计信息模型
    /// </summary>
    public class UserStat
    {
        /// <summary>关注数。</summary>
        [JsonPropertyName("following")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long Following { get; set; }

        /// <summary>私信数。</summary>
        [JsonPropertyName("whisper")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long Whisper { get; set; }

        /// <summary>黑名单人数。</summary>
        [JsonPropertyName("black")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long Black { get; set; }

        /// <summary>粉丝数。</summary>
        [JsonPropertyName("follower")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long Follower { get; set; }
    }

    /// <summary>
    /// UP主统计信息模型
    /// </summary>
    public class UpStat
    {
        /// <summary>视频稿件统计。</summary>
        [JsonPropertyName("archive")]
        public ArchiveStat Archive { get; set; } = new ArchiveStat();

        /// <summary>专栏文章统计。</summary>
        [JsonPropertyName("article")]
        public ArticleStat Article { get; set; } = new ArticleStat();

        /// <summary>获赞总数。</summary>
        [JsonPropertyName("likes")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long Likes { get; set; }

        /// <summary>视频总播放量（由 <see cref="Archive"/> 派生，不参与序列化）。</summary>
        [JsonIgnore]
        public long ArchiveView => Archive.View;

        /// <summary>专栏总阅读量（由 <see cref="Article"/> 派生，不参与序列化）。</summary>
        [JsonIgnore]
        public long ArticleView => Article.View;
    }

    /// <summary>
    /// 视频统计模型
    /// </summary>
    public class ArchiveStat
    {
        /// <summary>视频总播放量。</summary>
        [JsonPropertyName("view")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long View { get; set; }
    }

    /// <summary>
    /// 专栏统计模型
    /// </summary>
    public class ArticleStat
    {
        /// <summary>专栏总阅读量。</summary>
        [JsonPropertyName("view")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public long View { get; set; }
    }
}
