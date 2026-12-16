# SleepMusicPlayer

由 nanodevi 维护的 VRChat 眠境音乐歌词播放器。基于上游 1.1.16，支持双语歌词平滑滚动、封面柔焦背景、弹幕和可选的多舞台下载调度。

- 包 ID 为 `com.nanodevi.sleep-music-player`。请勿与原版同时安装，两者共用资源 GUID 和脚本类型。
- 使用 Unity 2022.3 和 VRChat Worlds SDK 3.7.0 或更高版本。
- 在「Tools → 眠境音乐播放器」中创建纯歌词与封面舞台，绑定已有播放器，检查文字组件字体并配置接口。也可在「接口与音乐池一键配置」窗口查找或创建舞台并自动绑定。完整播放器预制件另需 VizVid 和外部资源。
- 默认由舞台自行下载。只有宿主已实现调度器时才启用 `coordinateDownloads`。

[VPM 安装源](https://nanodevi.github.io/vpm/index.json) · [使用与迁移说明](https://github.com/nanodevi/SleepMusicPlayer#readme) · [更新日志](https://github.com/nanodevi/SleepMusicPlayer/blob/main/CHANGELOG.md) · [原项目](https://github.com/vrc-lpos/SleepMusicPlayer-VPM)

保留原作者 xiaoxnmv 的 MIT 许可，详见包内 LICENSE。
