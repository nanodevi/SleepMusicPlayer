# SleepMusicPlayer

由 [nanodevi](https://github.com/nanodevi) 维护的 VRChat 眠境音乐歌词播放器，基于 [SleepMusicPlayer-VPM 1.1.16](https://github.com/vrc-lpos/SleepMusicPlayer-VPM/releases/tag/v1.1.16)。提供双语歌词、逐字上色、封面背景和弹幕，可配合已有的视频播放器使用。

**[添加 VPM 源](https://nanodevi.github.io/vpm/)** · [下载 1.2.1](https://github.com/nanodevi/SleepMusicPlayer/releases/tag/v1.2.1) · [更新日志](CHANGELOG.md)

## 安装

在 VCC 或 ALCOM 的仓库管理中添加以下地址，确认仓库名称为 **幻梦幻不梦蝶 · nanodevi**。打开世界项目的包管理，搜索 `SleepMusicPlayer` 并安装。

```text
https://nanodevi.github.io/vpm/index.json
```

如果项目中已有原版，请先按下方迁移步骤操作。请勿把 GitHub 自动生成的 Source code 压缩包当作 VPM 安装包。

## 在 Unity 中使用

- 包 ID 为 `com.nanodevi.sleep-music-player`，源码位于 [Packages/com.nanodevi.sleep-music-player](Packages/com.nanodevi.sleep-music-player)。
- 使用 Unity 2022.3 和 VRChat Worlds SDK 3.7.0 或更高版本。测试项目使用 Unity 2022.3.22f1 和 Worlds SDK 3.10.4。
- 新项目可将上述包目录完整复制到 Unity 项目的 `Packages/` 下，保留所有 `.meta` 文件。已有原版的项目请先阅读下方迁移说明。
- 在 Unity 的「Tools → 眠境音乐播放器」中创建纯歌词与封面舞台，拖入已有播放器进行绑定。通过「接口与音乐池一键配置」设置接口、世界 ID 和槽位。没有舞台时，可在配置窗口点击「查找或创建舞台并自动绑定」。请使用与接口格式匹配的服务。
- 搭配 [ProTV Enhancer 1.0.1](https://github.com/nanodevi/ProTVEnhancer) 或更高版本，选中 ProTV 后可使用「Tools → 幻梦幻不梦蝶 → ProTV 增强 → 一键安装控制台与 SleepMusic」。

## 从原版迁移

本包沿用上游的资源 GUID、程序集和脚本类名。**同一项目只能安装一个版本**，否则会出现 GUID 和类型冲突。

1. 备份项目，保存场景并关闭 Unity。若原包有本地修改，另外备份原包。
2. 移除旧包 `com.miaobai.sleep-music-player`，检查 VPM 清单中原条目已移除。在重新打开项目前放入新包。
3. 打开 Unity，等待 UdonSharp 编译完成，核对场景中的播放器绑定、字幕字体和封面材质。

## 集成注意事项

- 推荐使用纯舞台预制体。默认使用 Unity 内置字体。为保证多语言字形覆盖，可按项目需要指定支持目标语言的字体。
- 完整播放器预制体还引用 VizVid 和外部 UI 资源。只安装 Worlds SDK 不能保证这些引用都能解析。
- 多舞台下载调度默认关闭。只有宿主提供调度器时才开启 `coordinateDownloads`。宿主通过 `SetExternalUrl` 提供当前地址，按 `_TextPriority` 选取任务并调用 `_DispatchStageText` 和 `_DispatchCover`，通过 `GetMediaTitle`、`_TitleErrors` 读取标题与错误状态。宿主的点歌队列和场景不包含在本包中。

## 本地打包

在干净的工作区中更新包清单的版本和下载地址，编写更新日志，然后从仓库根目录运行 `python scripts/build_vpm.py`。脚本会生成 `dist/` 下的安装包和校验文件。将 ZIP、校验文件与包内的 `package.json` 附到对应的 GitHub Release，再在 [统一源仓库](https://github.com/nanodevi/vpm) 运行 `python scripts/update.py` 并提交清单。

## 来源与许可

原项目由 [vrc-lpos](https://github.com/vrc-lpos/SleepMusicPlayer-VPM) 发布，保留原作者 xiaoxnmv 的 [MIT 许可与版权声明](LICENSE)。本仓库从原版 VPM 发布包建立基线，独立维护后续修改。
