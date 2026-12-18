# 云打包（免费，手机就能操作）
方案：GitHub Actions + GameCI，公开仓库免费。
需要 John 本人提供/操作（密码不要发聊天）：
1. GitHub 账号（免费注册）
2. Unity 账号（免费 Personal 许可证）
3. 在 GitHub 仓库 Settings → Secrets and variables → Actions 添加：
   UNITY_LICENSE（.ulf 许可证文件内容）、UNITY_EMAIL、UNITY_PASSWORD
   ——直接填在 GitHub 页面，不要发给任何人。
4. 把本工程推到仓库，Actions → Build JianQi Android APK → Run workflow
5. 构建完成在 Actions 下载 JianQi-APK，里面是可安装 APK。
注意：.ulf 通常需 Unity Hub 生成；无电脑时可用 GameCI activation workflow 生成 .alf 再到 Unity 官网换 .ulf。
