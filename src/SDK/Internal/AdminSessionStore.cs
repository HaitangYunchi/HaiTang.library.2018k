/*----------------------------------------------------------------
 * 版权所有 (c) 2026 HaiTangYunchi  保留所有权利
 * 命名空间：HaiTang.Library.Api2018k.SDK.Internal
 * 文件名：AdminSessionStore
 * 描述：登录会话的 DPAPI 加密持久化
 *----------------------------------------------------------------*/

using HaiTang.Library.Api2018k.Internal.Json;
using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

namespace HaiTang.Library.Api2018k.SDK.Internal
{
    /// <summary>
    /// 会话存储：把登录状态用 Windows DPAPI（当前用户作用域）加密后落盘。
    /// </summary>
    /// <remarks>
    /// 非 Windows 平台自动跳过持久化（DPAPI 不可用），仅保留内存态会话。
    /// 读写失败不会抛出异常，只写日志，避免影响登录主流程。
    /// </remarks>
    internal sealed class AdminSessionStore
    {
        private static readonly byte[] Entropy =
            SHA256.HashData(Encoding.UTF8.GetBytes("HaiTang.AdminSdk.Session.v1"));

        private readonly string _filePath;

        /// <summary>
        /// 初始化会话存储。
        /// </summary>
        /// <param name="customPath">自定义文件路径，null 或空使用默认路径</param>
        public AdminSessionStore(string? customPath)
        {
            _filePath = string.IsNullOrWhiteSpace(customPath)
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "HaiTang", "AdminSdk", "session.bin")
                : customPath!;
        }

        /// <summary>
        /// 会话文件实际路径。
        /// </summary>
        public string FilePath => _filePath;

        /// <summary>
        /// 读取并解密会话，不存在或失败时返回 null。
        /// </summary>
        public PersistedSession? Load()
        {
            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            try
            {
                if (!File.Exists(_filePath))
                {
                    return null;
                }

                byte[] cipher = File.ReadAllBytes(_filePath);
                byte[] plain = ProtectedData.Unprotect(cipher, Entropy, DataProtectionScope.CurrentUser);
                return JsonConvert.DeserializeObject<PersistedSession>(
                    Encoding.UTF8.GetString(plain), JsonSettings.Admin);
            }
            catch (Exception ex)
            {
                Log.Warn($"AdminSdk 读取本地会话失败，已忽略：{ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 加密并保存会话。
        /// </summary>
        /// <param name="session">会话内容</param>
        public void Save(PersistedSession session)
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

            try
            {
                string? directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                byte[] plain = Encoding.UTF8.GetBytes(
                    JsonConvert.SerializeObject(session, JsonSettings.Admin));
                byte[] cipher = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(_filePath, cipher);
            }
            catch (Exception ex)
            {
                Log.Warn($"AdminSdk 保存本地会话失败：{ex.Message}");
            }
        }

        /// <summary>
        /// 删除本地会话文件。
        /// </summary>
        public void Clear()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    File.Delete(_filePath);
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"AdminSdk 删除本地会话失败：{ex.Message}");
            }
        }
    }
}
