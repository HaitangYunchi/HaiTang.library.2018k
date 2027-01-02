/*----------------------------------------------------------------
 * 版权所有 (c) 2025 HaiTangYunchi  保留所有权利
 * CLR版本：4.0.30319.42000
 * 公司名称：HaiTangYunchi
 * 命名空间： HaiTang.Library.Api2018k
 * 唯一标识：0a956093-73f2-4926-a70c-6d6a72c6ebf5
 * 文件名：Tools
 * 
 * 创建者：海棠云螭
 * 电子邮箱：haitangyunchi@126.com
 * 创建时间：2025/12/1 15:24:19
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

using Newtonsoft.Json;
using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace HaiTang.Library.Api2018k
{
    /// <summary>
    /// 提供一组常用的工具方法，用于执行各种通用操作。
    /// </summary>
    /// <remarks>
    /// 此类包含各种静态实用方法，用于简化常见的编程任务。
    /// 所有方法都是静态的，可以直接通过类名调用。
    /// </remarks>
    /// <example>
    /// <code>
    /// Tools.upgrade("downloanUrl");
    /// string MachineCode = Tools.GetMachineCodeEx();
    /// </code>
    /// </example>
    public static class Tools
    {
        private static readonly Random _random = new();

        /// <summary>
        /// 敏感信息的同步对象。独立于被替换的字段，避免"锁对象随引用一起更换"导致互斥失效。
        /// </summary>
        private static readonly object _secretLock = new();

        // 敏感信息：软件实例ID、开发者密钥、机器码盐值
        private static SecureString _softwareId = new();
        private static SecureString _developerKey = new();
        private static SecureString _machineCodeSalt = new();

        // 静态构造函数：从安全源加载盐值
        static Tools()
        {
            // 注意：实际生产环境应从加密配置文件或环境变量中读取，此处仅为演示。
            // 即使硬编码，字符串也仅在静态构造函数中短暂存在，随即存入 SecureString 并允许 GC 回收。
            string salt = "k3apRuJR2j388Yy5CWxfnXrHkwg3AvUntgVhuUMWBDXDEsyaeX7Ze3QbvmejbqSz";
            foreach (char c in salt)
                _machineCodeSalt.AppendChar(c);
            _machineCodeSalt.MakeReadOnly();
        }

        #region 公有方法

        /// <summary>
        /// 更新程序
        /// </summary>
        /// <param name="downloadUrl">下载地址</param>
        public static void upgrade(string downloadUrl)
        {
            try
            {
                string mainAssemblyPath = Process.GetCurrentProcess().MainModule.FileName;
                string updaterExePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "upgrade.exe");

                if (!File.Exists(updaterExePath))
                    return;

                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = updaterExePath,
                    Arguments = $"\"{downloadUrl}\" \"{mainAssemblyPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(startInfo);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "启动更新程序失败");
                throw new Exception($"启动更新程序失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取机器码（旧版，已过时）
        /// </summary>
        [Obsolete("请使用 GetMachineCodeEx() 以获得更好的机器码，2027年01月01日正式禁用此方法", true)]
        public static string GetMachineCode()
        {
            try
            {
                string cpuId = GetCpuId();
                string motherboardId = GetMotherboardId();
                return GenerateFormattedCode(cpuId, motherboardId);
            }
            catch
            {
                return GenerateErrorCode();
            }
        }

        /// <summary>
        /// 获取机器码（新版，使用安全盐值）
        /// </summary>
        /// <returns>128字符长度的十六进制字符串</returns>
        public static string GetMachineCodeEx()
        {
            try
            {
                string cpuId = GetCpuId();
                string motherboardId = GetMotherboardId();
                // 从 Constants 安全获取盐值
                string salt = Tools.ExecuteWithMachineCodeSalt(s => s);
                string composite = $"{cpuId}-{motherboardId}-{salt}";
                return Sha512(composite);
            }
            catch
            {
                return GenerateErrorCode();
            }
        }

        /// <summary>
        /// 生成随机字符串
        /// </summary>
        /// <param name="length">字符串长度</param>
        /// <param name="type">模式：0=字母+数字，1=字母，2=数字，3=大写字母，4=大写字母+数字，其他=默认模式</param>
        public static string GenerateRandomString(int length, int type = 0)
        {
            string chars = type switch
            {
                1 => "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ",
                2 => "123456789",
                3 => "ABCDEFGHJKLMNPQRSTUVWXYZ",
                4 => "ABCDEFGHJKLMNPQRSTUVWXYZ123456789",
                _ => "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ123456789"
            };
            var result = new char[length];
            for (int i = 0; i < length; i++)
                result[i] = chars[_random.Next(chars.Length)];
            return new string(result);
        }

        /// <summary>
        /// 生成密码学安全的随机盐值
        /// </summary>
        /// <param name="length">盐值的字节长度，默认为64字节</param>
        public static string GenerateSalt(int length = 64)
        {
            if (length <= 0)
                throw new ArgumentOutOfRangeException(nameof(length), "盐值长度必须大于0");
            var randomBytes = new byte[length];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
                return Convert.ToBase64String(randomBytes);
            }
        }

        /// <summary>
        /// 计算输入字符串的SHA-256哈希值
        /// </summary>
        public static string Sha256(string input)
        {
            if (string.IsNullOrEmpty(input))
                throw new ArgumentNullException(nameof(input));
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = sha256.ComputeHash(bytes);
                return Convert.ToHexString(hashBytes);
            }
        }

        /// <summary>
        /// 计算输入字符串的SHA-512哈希值
        /// </summary>
        public static string Sha512(string input)
        {
            if (string.IsNullOrEmpty(input))
                throw new ArgumentNullException(nameof(input));
            using (SHA512 sha512 = SHA512.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = sha512.ComputeHash(bytes);
                return Convert.ToHexString(hashBytes);
            }
        }


        #region 2018K服务端加密解密

        /// <summary>
        /// 将模型序列化为规范 JSON：数字为数字、布尔为 <c>true</c>/<c>false</c>、中文不转义。
        /// </summary>
        /// <param name="value">待序列化的对象</param>
        /// <param name="indented">是否缩进输出，默认 true</param>
        /// <returns>规范 JSON 文本。不会出现 <c>"y"</c>/<c>"n"</c> 布尔语义值，也不会把数字写成字符串。</returns>
        /// <remarks>
        /// 所有"把模型转成 JSON 交给消费方查看/落盘"的场景都应走本入口，
        /// 内部使用与 <c>/v3</c> 一致的统一序列化设置（参见 <c>JsonSettings</c>）。
        /// </remarks>
        public static string ToJson(object value, bool indented = true)
        {
            if (value is null)
            {
                return "null";
            }

            JsonSerializerSettings settings = Internal.Json.JsonSettings.Create(
                indented ? Formatting.Indented : Formatting.None);
            return JsonConvert.SerializeObject(value, settings);
        }

        /// <summary>
        /// 对敏感信息（openId、开发者密钥、token、agentKey、密码）做掩码，用于日志输出。
        /// </summary>
        /// <param name="value">原始敏感值</param>
        /// <returns>
        /// 长度 ≤ 8 时返回“前 2 位 + ***”；长度 &gt; 8 时返回“前 4 位 + *** + 后 4 位”；
        /// 空值返回空字符串。
        /// </returns>
        /// <remarks>
        /// SDK 自身不会把完整密钥写入日志；调用方若需打印凭据排查问题，必须经过本方法。
        /// 例如：<c>Log.Info($"token={Tools.MaskSecret(token)}")</c>。
        /// </remarks>
        public static string MaskSecret(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Length <= 8
                ? string.Concat(value.AsSpan(0, 2), "***")
                : string.Concat(value.AsSpan(0, 4), "***", value.AsSpan(value.Length - 4));
        }

        /// <summary>
        /// 使用AES算法加密指定的数据对象。
        /// </summary>
        /// <param name="data">要加密的数据对象，将被序列化为JSON字符串。</param>
        /// <param name="key">加密密钥，十六进制字符串。</param>
        /// <returns>加密后的Base64字符串。</returns>
        public static string ServerEncrypt(object data, string key)
        {
            // 将数据转换为JSON字符串（统一设置：数字为数字、布尔为 true/false）
            string plaintext = JsonConvert.SerializeObject(data, Internal.Json.JsonSettings.V3);
            return ServerEncryptCore(plaintext, key);
        }

        /// <summary>
        /// 使用AES算法加密一段已经是 JSON 的文本（服务端报文格式）。
        /// </summary>
        /// <param name="json">要加密的 JSON 文本，原样参与加密，不再做二次序列化。</param>
        /// <param name="key">加密密钥，十六进制字符串（32/48/64 位）。</param>
        /// <returns>加密后的Base64字符串。</returns>
        /// <remarks>
        /// 与 <see cref="ServerEncrypt(object, string)"/> 使用同一套算法：AES-CBC + 16 字节全零固定 IV + PKCS7。
        /// 适用于调用方已经拿到 JSON 字符串（例如工具页手工粘贴报文）的场景，
        /// 避免把字符串再序列化成带引号的 JSON 导致服务端解析失败。
        /// </remarks>
        public static string ServerEncrypt(string json, string key)
        {
            if (json is null)
            {
                throw new ArgumentNullException(nameof(json));
            }

            return ServerEncryptCore(json, key);
        }

        /// <summary>
        /// 服务端报文加密核心实现：AES-CBC + 16 字节全零固定 IV + PKCS7。
        /// </summary>
        /// <param name="plaintext">明文。</param>
        /// <param name="key">加密密钥，十六进制字符串。</param>
        /// <returns>Base64 密文。</returns>
        private static string ServerEncryptCore(string plaintext, string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("密钥不能为空。", nameof(key));
            }

            // 使用AES加密
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = HexStringToByteArray(key);
                aesAlg.IV = new byte[16]; // 16字节全零IV
                aesAlg.Mode = CipherMode.CBC;
                aesAlg.Padding = PaddingMode.PKCS7;

                // 创建加密器
                ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

                // 加密数据
                using (MemoryStream msEncrypt = new MemoryStream())
                {
                    using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    {
                        using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                        {
                            swEncrypt.Write(plaintext);
                        }
                        byte[] encrypted = msEncrypt.ToArray();

                        // 转换为Base64字符串
                        return Convert.ToBase64String(encrypted);
                    }
                }
            }
        }
        /// <summary>
        /// 使用AES算法解密指定的Base64加密字符串。
        /// 支持标准AES格式和OpenSSL格式（以"Saltated__"开头）。
        /// </summary>
        /// <param name="encryptedData">加密后的Base64字符串。</param>
        /// <param name="key">解密密钥，十六进制字符串。</param>
        /// <returns>解密后的字符串，如果解密失败则返回异常信息。</returns>
        public static string ServerDecrypt(string encryptedData, string key)
        {
            try
            {
                return ServerDecryptToJson(encryptedData, key);
            }
            catch (Exception ex)
            {
                return $"程序异常: {ex.Message}";
            }
        }

        /// <summary>
        /// 使用AES算法解密服务端报文，解密失败时抛出异常而不是返回错误文本。
        /// </summary>
        /// <param name="encryptedData">加密后的Base64字符串（支持标准格式与 OpenSSL <c>Salted__</c> 格式）。</param>
        /// <param name="key">解密密钥，十六进制字符串。</param>
        /// <returns>解密后的字符串（服务端报文为 JSON 文本）。</returns>
        /// <exception cref="ArgumentException">密文或密钥为空。</exception>
        /// <exception cref="FormatException">密文不是合法的 Base64 文本。</exception>
        /// <exception cref="CryptographicException">密钥与密文不匹配，或密文已损坏。</exception>
        /// <remarks>
        /// 与 <see cref="ServerDecrypt(string, string)"/> 算法完全一致，区别仅在于错误处理方式：
        /// 本方法把异常抛给调用方，便于上层区分「密文非法」与「密钥不对」并给出准确提示。
        /// </remarks>
        public static string ServerDecryptToJson(string encryptedData, string key)
        {
            if (string.IsNullOrEmpty(encryptedData))
            {
                throw new ArgumentException("密文不能为空。", nameof(encryptedData));
            }

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentException("密钥不能为空。", nameof(key));
            }

            byte[] cipherBytes = Convert.FromBase64String(encryptedData);

            // 检查是否为 OpenSSL 格式（以 "Salted__" 开头）
            byte[] salt = null;
            if (cipherBytes.Length > 16 && Encoding.ASCII.GetString(cipherBytes, 0, 8) == "Salted__")
            {
                // 提取盐值（第9-16字节）
                salt = new byte[8];
                Array.Copy(cipherBytes, 8, salt, 0, 8);
                // 提取实际密文
                byte[] temp = new byte[cipherBytes.Length - 16];
                Array.Copy(cipherBytes, 16, temp, 0, temp.Length);
                cipherBytes = temp;
            }

            // 创建AES解密器
            using (Aes aesAlg = Aes.Create())
            {
                byte[] keyBytes = HexStringToByteArray(key);

                if (salt != null)
                {
                    // OpenSSL 格式：使用盐值派生密钥和IV
                    byte[] derived = OpenSslEVPBytesToKey(keyBytes, salt);
                    aesAlg.Key = derived.Take(32).ToArray();
                    aesAlg.IV = derived.Skip(32).Take(16).ToArray();
                }
                else
                {
                    aesAlg.Key = keyBytes;
                    aesAlg.IV = new byte[16];
                }

                aesAlg.Mode = CipherMode.CBC;
                aesAlg.Padding = PaddingMode.PKCS7;

                // 创建解密器
                ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

                // 执行解密
                using (MemoryStream msDecrypt = new MemoryStream(cipherBytes))
                {
                    using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    {
                        using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                        {
                            // 返回解密后的UTF8字符串
                            return srDecrypt.ReadToEnd();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// OpenSSL EVP_BytesToKey 算法实现
        /// 用于从密码和盐值派生密钥和IV
        /// </summary>
        private static byte[] OpenSslEVPBytesToKey(byte[] key, byte[] salt)
        {
            byte[] result = new byte[48]; // 32字节key + 16字节IV
            byte[] current = new byte[0];
            
            for (int i = 0; i < 3; i++)
            {
                byte[] input = current.Concat(key).Concat(salt).ToArray();
                using (MD5 md5 = MD5.Create())
                {
                    current = md5.ComputeHash(input);
                }
                Array.Copy(current, 0, result, i * 16, current.Length);
            }
            
            return result;
        }


        #endregion

        /// <summary>
        /// 生成一个合法的 AES-256 密钥（32 字节，输出 64 位大写十六进制字符串）。
        /// <para>使用密码学安全随机源生成，无偏置；自动排除全零、全 FF、单字节重复等弱密钥。</para>
        /// </summary>
        /// <returns>
        /// 可直接用于 <see cref="Encrypt(string, string)"/>、<see cref="Decrypt(string, string)"/>、
        /// <see cref="ServerEncrypt(object, string)"/>、<see cref="ServerDecrypt(string, string)"/> 的十六进制密钥。
        /// 注意：返回值是托管字符串明文，请勿写入日志或硬编码到源码。
        /// </returns>
        public static string GenerateAesKey()
        {
            const int keySizeInBytes = 32;   // AES-256
            const int maxAttempts = 8;

            byte[] key = new byte[keySizeInBytes];
            try
            {
                for (int attempt = 0; attempt < maxAttempts; attempt++)
                {
                    RandomNumberGenerator.Fill(key);
                    if (!IsWeakKey(key))
                    {
                        return Convert.ToHexString(key);   // 大写十六进制
                    }
                }

                // 概率上不可达（约 2^-256 量级），兜底返回最后一次生成结果
                return Convert.ToHexString(key);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }

        /// <summary>
        /// 判断密钥是否为弱密钥：所有字节完全相同（覆盖全 0x00、全 0xFF 以及单字节重复）。
        /// </summary>
        private static bool IsWeakKey(byte[] key)
        {
            byte first = key[0];
            foreach (byte b in key)
            {
                if (b != first)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// AES加密（简单模式，IV随机）
        /// </summary>
        public static string Encrypt(string plainText, string key)
        {
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = HexStringToByteArray(key);
                aesAlg.GenerateIV();
                ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);
                using (MemoryStream msEncrypt = new MemoryStream())
                {
                    msEncrypt.Write(aesAlg.IV, 0, aesAlg.IV.Length);
                    using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    using (StreamWriter swEncrypt = new StreamWriter(csEncrypt))
                        swEncrypt.Write(plainText);
                    return Convert.ToBase64String(msEncrypt.ToArray());
                }
            }
        }

        /// <summary>
        /// AES解密（简单模式）
        /// </summary>
        public static string Decrypt(string cipherText, string key)
        {
            byte[] fullData = Convert.FromBase64String(cipherText);
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = HexStringToByteArray(key);
                byte[] iv = new byte[16];
                Array.Copy(fullData, 0, iv, 0, iv.Length);
                aesAlg.IV = iv;
                byte[] _cipherText = new byte[fullData.Length - 16];
                Array.Copy(fullData, 16, _cipherText, 0, _cipherText.Length);
                ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);
                using (MemoryStream msDecrypt = new MemoryStream(_cipherText))
                using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                using (StreamReader srDecrypt = new StreamReader(csDecrypt))
                    return srDecrypt.ReadToEnd();
            }
        }

        /// <summary>
        /// AES加密（密码+盐模式）
        /// </summary>
        public static string Encrypt(string plainText, string password, string salt)
        {
            if (string.IsNullOrEmpty(plainText)) return plainText;
            using (var aes = Aes.Create())
            {
                byte[] saltBytes = Encoding.UTF8.GetBytes(salt);
                byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, saltBytes, 10000, HashAlgorithmName.SHA512, 32);
                aes.Key = key;
                aes.GenerateIV();
                using (var ms = new MemoryStream())
                {
                    ms.Write(aes.IV, 0, aes.IV.Length);
                    using (var encryptor = aes.CreateEncryptor(aes.Key, aes.IV))
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    using (var sw = new StreamWriter(cs))
                        sw.Write(plainText);
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        /// <summary>
        /// AES解密（密码+盐模式）
        /// </summary>
        public static string Decrypt(string cipherText, string password, string salt)
        {
            if (string.IsNullOrEmpty(cipherText)) return cipherText;
            var fullCipher = Convert.FromBase64String(cipherText);
            using (var aes = Aes.Create())
            {
                byte[] saltBytes = Encoding.UTF8.GetBytes(salt);
                byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, saltBytes, 10000, HashAlgorithmName.SHA512, 32);
                aes.Key = key;
                var iv = new byte[16];
                Array.Copy(fullCipher, 0, iv, 0, iv.Length);
                aes.IV = iv;
                using (var decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                using (var ms = new MemoryStream(fullCipher, iv.Length, fullCipher.Length - iv.Length))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs))
                    return sr.ReadToEnd();
            }
        }

        /// <summary>
        /// 尝试将字符串转换为布尔值，支持多种常见格式
        /// </summary>
        public static bool ToBoolean(string value, out bool result)
        {
            result = false;
            if (string.IsNullOrWhiteSpace(value)) return false;
            string normalized = value.Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "true":
                case "1":
                case "yes":
                case "y":
                case "on":
                case "enable":
                case "enabled":
                case "active":
                case "t":
                case "ok":
                case "okay":
                case "correct":
                case "right":
                case "positive":
                case "affirmative":
                case "aye":
                case "si":
                case "da":
                case "ja":
                case "はい":
                case "是":
                case "真":
                case "✓":
                case "√":
                    result = true; return true;
                case "false":
                case "0":
                case "no":
                case "n":
                case "off":
                case "disable":
                case "disabled":
                case "inactive":
                case "f":
                case "cancel":
                case "wrong":
                case "incorrect":
                case "negative":
                case "nay":
                case "no way":
                case "non":
                case "nein":
                case "нет":
                case "いいえ":
                case "否":
                case "假":
                case "✗":
                case "×":
                    result = false; return true;
                default:
                    return bool.TryParse(normalized, out result);
            }
        }

        /// <summary>
        /// 生成固定的盐值（SHA256哈希）
        /// </summary>
        public static string GetFixedSalt()
        {
            string[] mathConstants =
            {
                Math.PI.ToString("F15"),
                Math.E.ToString("F15"),
                ((1 + Math.Sqrt(5)) / 2 - 1).ToString("F15"),
                Math.Sqrt(2).ToString("F15"),
                Math.Log(2).ToString("F15")
            };
            StringBuilder seedBuilder = new StringBuilder();
            seedBuilder.Append("FIXED_SALT:");
            int maxLength = mathConstants.Max(c => c.Length);
            for (int i = 0; i < maxLength; i++)
            {
                for (int j = 0; j < mathConstants.Length; j++)
                {
                    if (i < mathConstants[j].Length)
                        seedBuilder.Append(mathConstants[j][i]);
                    if ((i * mathConstants.Length + j) % 5 == 0)
                    {
                        int charIndex = (i + j) % 52;
                        char mixedChar = charIndex < 26 ? (char)('A' + charIndex) : (char)('a' + charIndex - 26);
                        seedBuilder.Append(mixedChar);
                    }
                }
            }
            string baseSeed = seedBuilder.ToString();
            uint checksum = CalculateSecureChecksum(baseSeed);
            seedBuilder.Append($"|CS:{checksum:X}|VER:2.0");
            string seed = seedBuilder.ToString();
            return Sha256(seed);
        }

        // +++ 新增 RSA2 密钥对生成相关方法 +++
        /// <summary>
        /// RSA2 密钥对信息
        /// </summary>
        public class Rsa2KeyPair
        {
            /// <summary>公钥 (PEM 格式)</summary>
            public string? PublicKeyPem { get; internal set; }

            /// <summary>私钥 (PEM 格式)</summary>
            public string? PrivateKeyPem { get; internal set; }

            /// <summary>公钥 (XML 格式)</summary>
            public string? PublicKeyXml { get; internal set; }

            /// <summary>私钥 (XML 格式)</summary>
            public string? PrivateKeyXml { get; internal set; }

            /// <summary>密钥长度 (位)</summary>
            public int KeySize { get; internal set; }

            /// <summary>生成时间 (UTC)</summary>
            public DateTime GeneratedAt { get; internal set; } = DateTime.UtcNow;
        }

        /// <summary>
        /// 生成 RSA2 密钥对（同时返回 PEM 和 XML 格式）
        /// </summary>
        /// <param name="keySize">密钥长度，推荐 2048，范围 512~16384</param>
        /// <returns>包含公私钥信息的 Rsa2KeyPair 对象</returns>
        /// <exception cref="ArgumentException">密钥长度无效时抛出</exception>
        public static Rsa2KeyPair GenerateRsa2KeyPair(int keySize = 2048)
        {
            if (keySize < 512 || keySize > 16384)
                throw new ArgumentException("密钥长度必须在512~16384之间", nameof(keySize));

            using var rsa = RSA.Create(keySize);
            var pair = new Rsa2KeyPair
            {
                KeySize = keySize,
                PublicKeyPem = rsa.ExportRSAPublicKeyPem(),
                PrivateKeyPem = rsa.ExportRSAPrivateKeyPem(),
                PublicKeyXml = rsa.ToXmlString(false),
                PrivateKeyXml = rsa.ToXmlString(true)
            };
            return pair;
        }

        /// <summary>
        /// 生成 RSA2 密钥对，仅返回 PEM 格式的字符串元组
        /// </summary>
        /// <param name="privateKeyPem">私钥 PEM</param>
        /// <param name="publicKeyPem">公钥 PEM</param>
        /// <param name="keySize">密钥长度</param>
        public static void GenerateRsa2PemKeys(out string privateKeyPem, out string publicKeyPem, int keySize = 2048)
        {
            var pair = GenerateRsa2KeyPair(keySize);
            privateKeyPem = pair.PrivateKeyPem;
            publicKeyPem = pair.PublicKeyPem;
        }

        /// <summary>
        /// 生成 RSA2 密钥对，仅返回 XML 格式的字符串元组
        /// </summary>
        /// <param name="privateKeyXml">私钥 XML</param>
        /// <param name="publicKeyXml">公钥 XML</param>
        /// <param name="keySize">密钥长度</param>
        public static void GenerateRsa2XmlKeys(out string privateKeyXml, out string publicKeyXml, int keySize = 2048)
        {
            var pair = GenerateRsa2KeyPair(keySize);
            privateKeyXml = pair.PrivateKeyXml;
            publicKeyXml = pair.PublicKeyXml;
        }

        /// <summary>
        /// 保存 RSA2 密钥对到文件（PEM 格式）
        /// </summary>
        /// <param name="privateKeyFilePath">私钥文件路径</param>
        /// <param name="publicKeyFilePath">公钥文件路径</param>
        /// <param name="keySize">密钥长度</param>
        public static void SaveRsa2PemToFile(string privateKeyFilePath, string publicKeyFilePath, int keySize = 2048)
        {
            var pair = GenerateRsa2KeyPair(keySize);
            File.WriteAllText(privateKeyFilePath, pair.PrivateKeyPem, Encoding.UTF8);
            File.WriteAllText(publicKeyFilePath, pair.PublicKeyPem, Encoding.UTF8);
        }

        /// <summary>
        /// 保存 RSA2 密钥对到文件（XML 格式）
        /// </summary>
        /// <param name="privateKeyFilePath">私钥文件路径</param>
        /// <param name="publicKeyFilePath">公钥文件路径</param>
        /// <param name="keySize">密钥长度</param>
        public static void SaveRsa2XmlToFile(string privateKeyFilePath, string publicKeyFilePath, int keySize = 2048)
        {
            var pair = GenerateRsa2KeyPair(keySize);
            File.WriteAllText(privateKeyFilePath, pair.PrivateKeyXml, Encoding.UTF8);
            File.WriteAllText(publicKeyFilePath, pair.PublicKeyXml, Encoding.UTF8);
        }

        // +++ 结束 +++

        #region 设置方法（安全重载）

        /// <summary>
        /// 从 SecureString 设置软件ID，全程不产生托管字符串。
        /// </summary>
        /// <param name="secureValue">包含软件ID的 SecureString</param>
        /// <exception cref="ArgumentNullException">当 secureValue 为 null 时抛出</exception>
        public static void SetSoftwareId(SecureString secureValue)
        {
            if (secureValue == null)
                throw new ArgumentNullException(nameof(secureValue));

            SecureString next = CopyToReadOnlySecureString(secureValue);
            lock (_secretLock)
            {
                SecureString previous = _softwareId;
                _softwareId = next;
                previous.Dispose();
            }
        }

        /// <summary>
        /// 从 SecureString 设置开发者密钥，全程不产生托管字符串。
        /// </summary>
        /// <param name="secureValue">包含开发者密钥的 SecureString</param>
        /// <exception cref="ArgumentNullException">当 secureValue 为 null 时抛出</exception>
        public static void SetDeveloperKey(SecureString secureValue)
        {
            if (secureValue == null)
                throw new ArgumentNullException(nameof(secureValue));

            SecureString next = CopyToReadOnlySecureString(secureValue);
            lock (_secretLock)
            {
                SecureString previous = _developerKey;
                _developerKey = next;
                previous.Dispose();
            }
        }

        /// <summary>
        /// 一次性设置软件ID与开发者密钥，两者在同一把锁内整体替换。
        /// <para>相比分别调用 <see cref="SetSoftwareId"/> 与 <see cref="SetDeveloperKey"/>，
        /// 本方法保证并发读取时不会取到"新ID + 旧密钥"的跨批次组合。</para>
        /// </summary>
        /// <param name="softwareId">包含软件ID的 SecureString</param>
        /// <param name="developerKey">包含开发者密钥的 SecureString</param>
        /// <exception cref="ArgumentNullException">任一参数为 null 时抛出</exception>
        public static void SetCredentials(SecureString softwareId, SecureString developerKey)
        {
            if (softwareId == null)
                throw new ArgumentNullException(nameof(softwareId));

            if (developerKey == null)
                throw new ArgumentNullException(nameof(developerKey));

            // 先在锁外完成两次复制，缩短持锁时间；任一复制失败都不会改动现有凭据
            SecureString nextId = CopyToReadOnlySecureString(softwareId);
            SecureString nextKey = CopyToReadOnlySecureString(developerKey);

            lock (_secretLock)
            {
                SecureString previousId = _softwareId;
                SecureString previousKey = _developerKey;

                _softwareId = nextId;
                _developerKey = nextKey;

                previousId.Dispose();
                previousKey.Dispose();
            }
        }

        /// <summary>
        /// 把来源 <see cref="SecureString"/> 复制为一个新的只读实例，全程不产生托管字符串。
        /// </summary>
        private static SecureString CopyToReadOnlySecureString(SecureString source)
        {
            IntPtr ptr = IntPtr.Zero;
            char[]? buffer = null;
            try
            {
                ptr = Marshal.SecureStringToGlobalAllocUnicode(source);
                int length = source.Length;
                buffer = new char[length];
                Marshal.Copy(ptr, buffer, 0, length);

                SecureString copy = new();
                foreach (char c in buffer)
                    copy.AppendChar(c);
                copy.MakeReadOnly();
                return copy;
            }
            finally
            {
                if (buffer != null)
                    Array.Clear(buffer, 0, buffer.Length);
                if (ptr != IntPtr.Zero)
                    Marshal.ZeroFreeGlobalAllocUnicode(ptr);
            }
        }


        /// <summary>
        /// 将普通字符串转换为 SecureString
        /// </summary>
        /// <param name="input">普通字符串</param>
        public static SecureString CreateSecureString(string input)
        {
            var secureString = new SecureString();
            if (!string.IsNullOrEmpty(input))
            {
                foreach (char c in input)
                {
                    secureString.AppendChar(c);
                }
            }
            secureString.MakeReadOnly();
            return secureString;
        }

        #endregion

        #region 安全访问委托（获取敏感信息明文，用完自动擦除）

        /// <summary>
        /// 安全执行：获取软件ID明文，在委托内使用，用完自动擦除内存。
        /// </summary>
        public static T ExecuteWithSoftwareId<T>(Func<string, T> action)
        {
            return ExecuteWithSecretSnapshot(true, false, false, (id, _, _) => action(id));
        }

        /// <summary>
        /// 安全执行：获取开发者密钥明文，在委托内使用，用完自动擦除内存。
        /// </summary>
        public static T ExecuteWithDeveloperKey<T>(Func<string, T> action)
        {
            return ExecuteWithSecretSnapshot(false, true, false, (_, key, _) => action(key));
        }

        /// <summary>
        /// 安全执行：同时获取软件ID和开发者密钥明文。
        /// </summary>
        /// <remarks>两个值在同一把锁内一次性取出，保证拿到的是同一批次的 ID 与密钥。</remarks>
        public static T ExecuteWithBoth<T>(Func<string, string, T> action)
        {
            return ExecuteWithSecretSnapshot(true, true, false, (id, key, _) => action(id, key));
        }

        /// <summary>
        /// 安全执行：获取机器码盐值明文。
        /// </summary>
        public static T ExecuteWithMachineCodeSalt<T>(Func<string, T> action)
        {
            return ExecuteWithSecretSnapshot(false, false, true, (_, _, salt) => action(salt));
        }

        /// <summary>
        /// 在锁内把所需的 <see cref="SecureString"/> 复制为托管明文，解锁后再执行委托。
        /// <para>锁内完成 Marshal，避免"引用刚被替换并 Dispose"导致 <see cref="ObjectDisposedException"/>；
        /// 委托在解锁后执行，避免业务代码持锁引发死锁。</para>
        /// </summary>
        private static T ExecuteWithSecretSnapshot<T>(
            bool withSoftwareId,
            bool withDeveloperKey,
            bool withMachineCodeSalt,
            Func<string, string, string, T> action)
        {
            string softwareId = string.Empty;
            string developerKey = string.Empty;
            string machineCodeSalt = string.Empty;

            lock (_secretLock)
            {
                if (withSoftwareId)
                {
                    softwareId = MarshalSecret(_softwareId);
                }

                if (withDeveloperKey)
                {
                    developerKey = MarshalSecret(_developerKey);
                }

                if (withMachineCodeSalt)
                {
                    machineCodeSalt = MarshalSecret(_machineCodeSalt);
                }
            }

            return action(softwareId, developerKey, machineCodeSalt);
        }

        /// <summary>
        /// 把 <see cref="SecureString"/> 复制为托管明文并立即擦除非托管缓冲区。
        /// </summary>
        private static string MarshalSecret(SecureString secret)
        {
            IntPtr ptr = IntPtr.Zero;
            try
            {
                ptr = Marshal.SecureStringToGlobalAllocUnicode(secret);
                return Marshal.PtrToStringUni(ptr) ?? string.Empty;
            }
            finally
            {
                if (ptr != IntPtr.Zero)
                {
                    Marshal.ZeroFreeGlobalAllocUnicode(ptr);
                }
            }
        }

        #endregion

        #endregion


        #region 私有方法

        private static uint CalculateSecureChecksum(string input)
        {
            if (string.IsNullOrEmpty(input)) throw new ArgumentException("输入不能为空");
            const uint fnvPrime = 0x01000193;
            const uint fnvOffsetBasis = 0x811c9dc5;
            uint hash = fnvOffsetBasis;
            byte[] bytes = Encoding.UTF8.GetBytes(input);
            foreach (byte b in bytes)
            {
                hash ^= b;
                hash *= fnvPrime;
            }
            hash ^= hash >> 16;
            hash *= 0x85ebca6b;
            hash ^= hash >> 13;
            hash *= 0xc2b2ae35;
            hash ^= hash >> 16;
            return hash;
        }

        // 辅助方法：将十六进制字符串转换为字节数组
        private static byte[] HexStringToByteArray(string hex)
        {
            if (hex.Length % 2 != 0)
            {
                throw new ArgumentException("十六进制字符串长度必须是偶数");
            }

            byte[] bytes = new byte[hex.Length / 2];
            for (int i = 0; i < hex.Length; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }
            return bytes;
        }

        private static string GetMotherboardId()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard");
                using var collection = searcher.Get();
                var motherboardSn = collection.Cast<ManagementObject>()
                    .Select(mo => mo["SerialNumber"]?.ToString())
                    .FirstOrDefault(sn => !string.IsNullOrEmpty(sn));
                return motherboardSn ?? "UnknownMotherboard";
            }
            catch { return "UnknownMotherboard"; }
        }

        private static string GetCpuId()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor");
                using var collection = searcher.Get();
                var cpuId = collection.Cast<ManagementObject>()
                    .Select(mo => mo["ProcessorId"]?.ToString())
                    .FirstOrDefault(id => !string.IsNullOrEmpty(id));
                return cpuId ?? "UnknownCPU";
            }
            catch { return "UnknownCPU"; }
        }

        private static string GenerateFormattedCode(string cpuId, string motherboardId)
        {
            // 注意：此方法仅供旧版 GetMachineCode 使用，新版已通过 Constants 安全获取盐值
            string salt = Tools.ExecuteWithMachineCodeSalt(s => s);
            string composite = $"{cpuId}_{motherboardId}_{salt}";
            return FormatMachineCode(Sha256(composite));
        }

        private static string FormatMachineCode(string hash)
        {
            hash = hash.Length >= 20 ? hash.Substring(0, 20) : hash.PadRight(25, '0');
            return $"{hash.Substring(0, 5)}-{hash.Substring(5, 5)}-{hash.Substring(10, 5)}-{hash.Substring(15, 5)}";
        }

        private static string GenerateErrorCode()
        {
            string timestamp = DateTime.Now.ToString("yyyy-MMdd-HHmm");
            return $"ERR-{timestamp.Substring(0, 9)}-{Guid.NewGuid().ToString("N").Substring(0, 5)}";
        }

        #endregion
    }
}