using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace N_m3u8DL_CLI.GUI.Models
{
    /// <summary>
    /// 表示一个下载任务
    /// </summary>
    public class DownloadTask : INotifyPropertyChanged
    {
        public enum TaskStatus
        {
            Ready,      // 准备就绪
            Parsing,    // 解析中
            Downloading,// 下载中
            Paused,     // 已暂停
            Merging,    // 合并中
            Completed,  // 已完成
            Failed,     // 失败
            Deleting,   // 删除中
            Deleted     // 已删除
        }

        private string _id;
        private string _url;
        private string _name;
        private string _savePath;
        private string _saveFileName;
        private TaskStatus _status;
        private double _progress;
        private long _totalSize;
        private long _downloadedSize;
        private double _speed;
        private string _errorMessage;
        private DateTime _createdTime;
        private DateTime _startTime;
        private DateTime _endTime;
        private StringBuilder _logBuilder;

        // UI 渲染高频防抖限流计时器（商业级限频）
        private long _lastUiNotifyTick = 0;
        private const long NotifyIntervalTicks = 120 * 10000; // 120 毫秒限频周期 (1ms = 10000 ticks)

        // 新增 4 个高级参数，用于商业化专业配置
        private string _headers;
        private string _proxyAddress;
        private uint _maxThreads = 32;
        private long _maxSpeed = 0;

        public DownloadTask()
        {
            Id = Guid.NewGuid().ToString();
            CreatedTime = DateTime.Now;
            Status = TaskStatus.Ready;
            Progress = 0;
            _logBuilder = new StringBuilder();
        }

        /// <summary>
        /// 自定义请求伪装 Headers
        /// </summary>
        public string Headers
        {
            get => _headers;
            set
            {
                _headers = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 自定义代理网络地址
        /// </summary>
        public string ProxyAddress
        {
            get => _proxyAddress;
            set
            {
                _proxyAddress = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 并发下载最大线程数
        /// </summary>
        public uint MaxThreads
        {
            get => _maxThreads;
            set
            {
                _maxThreads = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 单任务下载限速 (KB/s)
        /// </summary>
        public long MaxSpeed
        {
            get => _maxSpeed;
            set
            {
                _maxSpeed = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 任务唯一ID
        /// </summary>
        public string Id
        {
            get => _id;
            set
            {
                _id = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 下载链接
        /// </summary>
        public string Url
        {
            get => _url;
            set
            {
                _url = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 任务名称
        /// </summary>
        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 保存路径
        /// </summary>
        public string SavePath
        {
            get => _savePath;
            set
            {
                _savePath = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 保存文件名
        /// </summary>
        public string SaveFileName
        {
            get => _saveFileName;
            set
            {
                _saveFileName = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 任务状态
        /// </summary>
        public TaskStatus Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StatusDisplay));
                
                // 触发状态变化事件
                StatusChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        
        /// <summary>
        /// 状态变化事件
        /// </summary>
        public event EventHandler StatusChanged;

        /// <summary>
        /// 下载进度 (0-100) (支持 120ms UI 限频防抖)
        /// </summary>
        public double Progress
        {
            get => _progress;
            set
            {
                if (Math.Abs(_progress - value) < 0.01) return;
                _progress = value;
                
                long currentTick = DateTime.UtcNow.Ticks;
                // 如果完成了 (100) 或者距离上次通知超过 120 毫秒，则派发属性改变通知
                if (value >= 100 || (currentTick - _lastUiNotifyTick) >= NotifyIntervalTicks)
                {
                    _lastUiNotifyTick = currentTick;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 总文件大小 (字节)
        /// </summary>
        public long TotalSize
        {
            get => _totalSize;
            set
            {
                _totalSize = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(FormattedTotalSize));
            }
        }

        /// <summary>
        /// 已下载大小 (字节) (与 Progress 共用 UI 限频)
        /// </summary>
        public long DownloadedSize
        {
            get => _downloadedSize;
            set
            {
                _downloadedSize = value;
                
                long currentTick = DateTime.UtcNow.Ticks;
                if (_progress >= 100 || (currentTick - _lastUiNotifyTick) >= NotifyIntervalTicks)
                {
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FormattedDownloadedSize));
                }
            }
        }

        /// <summary>
        /// 下载速度 (KB/s) (与 Progress 共用 UI 限频)
        /// </summary>
        public double Speed
        {
            get => _speed;
            set
            {
                _speed = value;
                
                long currentTick = DateTime.UtcNow.Ticks;
                if (value <= 0 || _progress >= 100 || (currentTick - _lastUiNotifyTick) >= NotifyIntervalTicks)
                {
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FormattedSpeed));
                }
            }
        }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string ErrorMessage
        {
            get => _errorMessage;
            set
            {
                _errorMessage = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedTime
        {
            get => _createdTime;
            set
            {
                _createdTime = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 任务开始时间
        /// </summary>
        public DateTime StartTime
        {
            get => _startTime;
            set
            {
                _startTime = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 任务结束时间
        /// </summary>
        public DateTime EndTime
        {
            get => _endTime;
            set
            {
                _endTime = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 面向界面展示的本地化任务状态。
        /// </summary>
        public string StatusDisplay
        {
            get
            {
                switch (Status)
                {
                    case TaskStatus.Ready: return "等待开始";
                    case TaskStatus.Parsing: return "正在解析";
                    case TaskStatus.Downloading: return "正在下载";
                    case TaskStatus.Paused: return "已暂停";
                    case TaskStatus.Merging: return "正在合并";
                    case TaskStatus.Completed: return "已完成";
                    case TaskStatus.Failed: return "下载失败";
                    case TaskStatus.Deleting: return "正在删除";
                    case TaskStatus.Deleted: return "已删除";
                    default: return "未知状态";
                }
            }
        }

        /// <summary>
        /// 格式化的总大小
        /// </summary>
        public string FormattedTotalSize => FormatSize(TotalSize);

        /// <summary>
        /// 格式化的已下载大小
        /// </summary>
        public string FormattedDownloadedSize => FormatSize(DownloadedSize);

        /// <summary>
        /// 格式化的下载速度
        /// </summary>
        public string FormattedSpeed
        {
            get
            {
                if (Speed <= 0)
                    return "0 KB/s";
                else if (Speed < 1024)
                    return $"{Speed:F1} KB/s";
                else
                    return $"{Speed / 1024:F1} MB/s";
            }
        }

        /// <summary>
        /// 获取任务日志
        /// </summary>
        public string Log => _logBuilder.ToString();

        /// <summary>
        /// 添加日志
        /// </summary>
        public void AddToLog(string message)
        {
            if (!string.IsNullOrEmpty(message))
            {
                _logBuilder.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
                OnPropertyChanged(nameof(Log));
            }
        }

        /// <summary>
        /// 将字节大小格式化为可读的字符串
        /// </summary>
        private string FormatSize(long bytes)
        {
            if (bytes < 0)
                return "未知";

            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int unitIndex = 0;

            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return $"{size:F2} {units[unitIndex]}";
        }

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }
}
