# 一起编辑《惠山·知鱼幻境》

## 第一次打开

1. 接受仓库邀请。在 GitHub Desktop 登录被邀请的账号，用 **File → Clone Repository** 选择 `huishan-cuiyu`。选择一个空的本地目录。
2. 在 Unity Hub 添加刚克隆的根目录。能同时看到 `Assets`、`Packages`、`ProjectSettings` 就选对了。
3. 用 **Unity 6000.6.6f1** 打开，等第一次导入完成。双击 `Assets/Scenes/05 水乐亭.unity`，点击 Play。检查 Console 有没有红色错误，点击路面确认翠羽能走动。
4. 已经有本地 Git 仓库的同学直接用该目录。下载的 ZIP 不带提交历史，后续协作请使用克隆。

## 完成一次改动

以调整知鱼桥镜头为例。

1. 在 GitHub 的 **Issues → New issue** 选“开发或美术任务”。写清楚要改什么、准备碰哪些文件，在 **Assignees** 认领任务。动同一场景或预制体前，先在任务里和其他人约好顺序。
2. 在 GitHub Desktop 保存好手头的工作，确认 **Changes** 为空。切到 `main`，点击 **Fetch origin**，有更新时点击 **Pull origin**。
3. 从最新的 `main` 新建分支，例如 `scene/06-bridge-camera`。在 Unity 里修改、保存并运行对应关卡。
4. 回到 **Changes** 核对文件。将资源和同名 `.meta` 一起提交。提交说明可以写“知鱼桥｜调低上桥前的镜头，保留栏杆提示”。点击 **Commit to …** 后再点 **Publish branch** 或 **Push origin**，组员才能看到改动。
5. 点击 **Create Pull Request**，目标分支选 `main`。附操作步骤、截图或实测结果。如果合并就能完成任务，描述中写 `Closes #12`，将 12 换成真实任务号。请组员看过再合并。
6. 合并后回到 `main`，重新拉取。切分支或拉取前先保存并关闭正在编辑的场景，以免本机旧状态覆盖新文件。

## 避免资源丢失

- 在 Unity 的 Project 窗口移动、重命名和删除资源。保留 `Visible Meta Files` 和 `Force Text`。
- `Assets/Generated` 里有场景实际引用的资源，请保留。构建输出放到 `Builds/`，截图或短视频可以附在 Issue 和 Pull Request 中。
- 日常 Mac 构建使用 **Garden → Build light guide for Mac**。`CuiyuImport.BuildMac` 会先从美术目录的 PaperChick.glb 更新四关共用的角色预制体，再构建 Mac 游戏。
- 遇到 `.unity`、`.prefab` 或 `.meta` 冲突时，先保留双方分支，和另一位编辑者逐项确认。不要整份覆盖或强推 `main`。

## 查看和恢复版本

在 GitHub Desktop 的 **History** 选择提交，可逐个查看修改过的文件。首个提交 `d53c169` 保留了翠羽版原工程。想比对最初效果时，从该提交新建分支。需要撤销一次已共享的普通提交时，从最新 `main` 新建修复分支，找到该提交并用 **Revert changes in commit** 创建反向提交。验证后通过 Pull Request 合并，原有记录会保留。
