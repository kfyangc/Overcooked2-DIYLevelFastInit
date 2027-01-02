# 诊断与实机回归

查看 `BepInEx/LogOutput.log` 和 OC2DIYLevel 自身的调试日志。

| 日志关键字 | 排查方向 |
| --- | --- |
| `DIY sets ready` | 已发布和排除的关卡集数量 |
| `Excluded` | 转换、依赖或文件变动导致的关卡集隔离 |
| `x64 converter PID` | 转换器已完成握手，日志同时输出待处理文件数与 `budget=auto` 或固定预算字节数。无需转换时不会启动 |
| `automatic conversion budget` | 当前自动预算（MiB），首次采样及相对上次记录变化至少 128 MiB 时输出 |
| `x64 converter failed` | 检查 Windows 架构、.NET Framework 版本、BepInEx 缓存目录写入和执行权限 |
| `CAB index skipped` | 无法解析资源引用，依赖判断可能不完整 |
| `Failed to load CAB dependency` | 进图时无法打开依赖包 |
| `shared bundle failed to load` | 共享包异步与同步加载均失败 |
| `DIY preparation failed` | 核心文件、原生目录或启动协程错误 |
| `Unexpected DIYLevel call count` | 插件版本或其他补丁改变了原生 IL |

## 实机回归清单

1. 用有备份的 LZMA 关卡集观察转换期间是否能进入餐车、邀请好友并游玩官方关卡。检查原版和 LevelBrowser 都无法提前进入 DIY。
2. 混合已缓存关卡集、新地图、损坏场景和已知依赖集。确认失败集及其依赖不可选，无关关卡集仍可进入，修复后重新出现。
3. 对比世界地图与 LevelBrowser 普通、练习、生存直达。验证配置、存档、结算、退出后再开另一关。
4. 分别在餐车、选档和游玩期间增删地图，检查目录顺序、封面、菜单及刷新时机。
5. 联机核验客机缺包、转换未完成、版本不符和正常联机。验证超过 15 个脏盘的同步及大量脏盘销毁。
6. 连续跨集切换并记录进程内存、依赖重复加载和退出后的资源释放。
