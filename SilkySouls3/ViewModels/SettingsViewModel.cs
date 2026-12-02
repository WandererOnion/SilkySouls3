using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using H.Hooks;
using SilkySouls3.Core;
using SilkySouls3.Enums;
using SilkySouls3.Interfaces;
using SilkySouls3.Utilities;
using SilkySouls3.Views;
using Key = H.Hooks.Key;

namespace SilkySouls3.ViewModels
{
    public class SettingsViewModel : BaseViewModel
    {
        private readonly ISettingsService _settingsService;
        private readonly HotkeyManager _hotkeyManager;
        private readonly ActivateOnLaunchViewModel _activateOnLaunchViewModel;
        private ActivateOnLaunchWindow _activateOnLaunchWindow;

        private readonly Dictionary<string, HotkeyBindingViewModel> _hotkeyLookup;

        private string _currentSettingHotkeyId;
        private LowLevelKeyboardHook _tempHook;
        private Keys _currentKeys;

        private bool _isLoaded;
        private bool _isAttached;

        public Dictionary<string, List<HotkeyBindingViewModel>> Hotkeys { get; }

        #region Properties

        private bool _isEnableHotkeysEnabled;

        public bool IsEnableHotkeysEnabled
        {
            get => _isEnableHotkeysEnabled;
            set
            {
                if (SetProperty(ref _isEnableHotkeysEnabled, value))
                {
                    SettingsManager.Default.EnableHotkeys = value;
                    SettingsManager.Default.Save();
                    if (_isEnableHotkeysEnabled) _hotkeyManager.Start();
                    else _hotkeyManager.Stop();
                }
            }
        }

        private bool _isStutterFixEnabled;

        public bool IsStutterFixEnabled
        {
            get => _isStutterFixEnabled;
            set
            {
                if (!SetProperty(ref _isStutterFixEnabled, value)) return;
                SettingsManager.Default.StutterFix = value;
                SettingsManager.Default.Save();
                if (_isLoaded) _settingsService.ToggleStutterFix(_isStutterFixEnabled);
            }
        }

        private bool _isAlwaysOnTopEnabled;

        public bool IsAlwaysOnTopEnabled
        {
            get => _isAlwaysOnTopEnabled;
            set
            {
                if (!SetProperty(ref _isAlwaysOnTopEnabled, value)) return;
                SettingsManager.Default.AlwaysOnTop = value;
                SettingsManager.Default.Save();
                var mainWindow = Application.Current.MainWindow;
                if (mainWindow != null) mainWindow.Topmost = _isAlwaysOnTopEnabled;
            }
        }

        private bool _isDisableMenuMusicEnabled;

        public bool IsDisableMenuMusicEnabled
        {
            get => _isDisableMenuMusicEnabled;
            set
            {
                if (!SetProperty(ref _isDisableMenuMusicEnabled, value)) return;
                SettingsManager.Default.DisableMenuMusic = value;
                SettingsManager.Default.Save();
                if (_isAttached) _settingsService.ToggleDisableMusic(_isDisableMenuMusicEnabled);
            }
        }

        private bool _isHotkeyReminderEnabled;

        public bool IsHotkeyReminderEnabled
        {
            get => _isHotkeyReminderEnabled;
            set
            {
                if (!SetProperty(ref _isHotkeyReminderEnabled, value)) return;
                SettingsManager.Default.HotkeyReminder = value;
                SettingsManager.Default.Save();
            }
        }

        private bool _isDefaultSoundChangeEnabled;

        public bool IsDefaultSoundChangeEnabled
        {
            get => _isDefaultSoundChangeEnabled;
            set
            {
                if (!SetProperty(ref _isDefaultSoundChangeEnabled, value)) return;
                SettingsManager.Default.DefaultSoundChangeEnabled = value;
                SettingsManager.Default.Save();
            }
        }

        private int _defaultSoundVolume;

        public int DefaultSoundVolume
        {
            get => _defaultSoundVolume;
            set
            {
                if (!SetProperty(ref _defaultSoundVolume, value)) return;
                if (!IsDefaultSoundChangeEnabled) return;
                SettingsManager.Default.DefaultSoundVolume = value;
                SettingsManager.Default.Save();
            }
        }

        #endregion

        public System.Windows.Input.ICommand OpenActivateOnLaunchCommand { get; }

        public SettingsViewModel(ISettingsService settingsService, HotkeyManager hotkeyManager,
            IStateService stateService, ActivateOnLaunchViewModel activateOnLaunchViewModel)
        {
            _settingsService = settingsService;
            _hotkeyManager = hotkeyManager;
            _activateOnLaunchViewModel = activateOnLaunchViewModel;

            OpenActivateOnLaunchCommand = new DelegateCommand(OpenActivateOnLaunch);

            Hotkeys = new Dictionary<string, List<HotkeyBindingViewModel>>
            {
                ["Player"] =
                [
                    new("红泪石戒指血量设置", HotkeyActions.Rtsr),
                    new("最大生命值", HotkeyActions.MaxHp),
                    new("死亡", HotkeyActions.Die),
                    new("设置自定义生命值", HotkeyActions.SetCustomHp),
                    new("保存位置1", HotkeyActions.SavePos1),
                    new("保存位置2", HotkeyActions.SavePos2),
                    new("恢复位置1", HotkeyActions.RestorePos1),
                    new("恢复位置2", HotkeyActions.RestorePos2),
                    new("不会死亡", HotkeyActions.NoDeath),
                    new("一击必杀", HotkeyActions.OneShot),
                    new("不受伤害", HotkeyActions.PlayerNoDamage),
                    new("无限精力", HotkeyActions.InfiniteStamina),
                    new("不消耗道具", HotkeyActions.NoGoodsConsume),
                    new("无限专注值", HotkeyActions.InfiniteFp),
                    new("无限耐久", HotkeyActions.InfiniteDurability),
                    new("隐形", HotkeyActions.Invisible),
                    new("无声", HotkeyActions.Silent),
                    new("不消耗弹药", HotkeyActions.NoAmmoConsume),
                    new("无限韧性", HotkeyActions.InfinitePoise),
                    new("不被命中", HotkeyActions.NoHit),
                    new("持续回血", HotkeyActions.HealOverTime),
                    new("专注值回复", HotkeyActions.FpRegen),
                    new("余火", HotkeyActions.Ember),
                    new("休息", HotkeyActions.Rest),
                    new("应用特殊效果", HotkeyActions.ApplySpEffect),
                    new("移除特殊效果", HotkeyActions.RemoveSpEffect),
                    new("显示当前生效的特殊效果", HotkeyActions.ShowActiveSpEffects),
                    new("切换速度", HotkeyActions.TogglePlayerSpeed),
                    new("提高速度", HotkeyActions.IncreasePlayerSpeed),
                    new("降低速度", HotkeyActions.DecreasePlayerSpeed),
                ],
                ["Enemies"] =
                [
                    new("禁用所有AI", HotkeyActions.DisableAi),
                    new("所有敌人不会死亡", HotkeyActions.AllNoDeath),
                    new("所有敌人不受伤害", HotkeyActions.AllNoDamage),
                    new("所有敌人无法移动", HotkeyActions.AllNoMove),
                    new("所有敌人无法攻击", HotkeyActions.AllNoAttack),
                    new("重复所有敌人动作", HotkeyActions.AllRepeatAct),
                    new("敌人索敌视图", HotkeyActions.EnemyTargetingView),
                    new("显示导航路线", HotkeyActions.DrawNavigation),
                    new("薪王化身直剑阶段", HotkeyActions.SetSwordPhase),
                    new("薪王化身枪阶段", HotkeyActions.SetLancePhase),
                    new("薪王化身曲剑阶段", HotkeyActions.SetCurvedPhase),
                    new("薪王化身法杖阶段", HotkeyActions.SetStaffPhase),
                    new("薪王化身葛温阶段", HotkeyActions.SetGwynPhase),
                    new("锁定阶段", HotkeyActions.PhaseLock),
                    new("施放灵魂结晶块", HotkeyActions.CastSoulmass),
                    new("移除灵魂结晶块", HotkeyActions.RemoveSoulmass),
                    new("无限灵魂结晶块", HotkeyActions.EndlessSoulmass),
                    new("不受硬直", HotkeyActions.CinderNoStagger),
                    new("放置棱彩石", HotkeyActions.PlacePrismStones),
                    new("阻止教宗召唤分身", HotkeyActions.PontiffNoClone),
                    new("强制妖王进入第二阶段", HotkeyActions.OceirosPhaseTwo),
                    new("跳过风暴之王阶段", HotkeyActions.SkipKingOfTheStorm),
                    new("幽邃主教群第二阶段", HotkeyActions.DeaconsPhaseTwo),
                    new("幽邃主教群第二阶段（移动主教）", HotkeyActions.DeaconsPhaseTwoWithMove),
                    new("在幽邃主教雾门放下10个头骨", HotkeyActions.DropDeaconSkulls),
                    new("循环猎龙铠甲左侧动画", HotkeyActions.CycleLeftButterflyAnimation),
                    new("循环猎龙铠甲右侧动画", HotkeyActions.CycleRightButterflyAnimation),
                ],
                ["Target"] =
                [
                    new("启用目标选项", HotkeyActions.EnableTargetOptions),
                    new("禁用目标AI", HotkeyActions.DisableTargetAi),
                    new("锁定生命值", HotkeyActions.FreezeHp),
                    new("击杀目标", HotkeyActions.KillTarget),
                    new("目标视图", HotkeyActions.TargetView),
                    new("设置目标自定义生命值", HotkeyActions.TargetCustomHp),
                    new("重复动作", HotkeyActions.TargetRepeatAct),
                    new("提高速度", HotkeyActions.IncreaseTargetSpeed),
                    new("降低速度", HotkeyActions.DecreaseTargetSpeed),
                    new("切换速度", HotkeyActions.ToggleTargetSpeed),
                    new("显示全部抗性", HotkeyActions.ShowAllResistances),
                    new("显示防御力", HotkeyActions.ShowDefenses),
                    new("禁用目标以外的所有AI", HotkeyActions.DisableAllExceptTargetAi),
                    new("将目标移动到玩家位置", HotkeyActions.MoveTargetToPlayer),
                    new("无法攻击", HotkeyActions.TargetNoAttack),
                    new("无法移动", HotkeyActions.TargetNoMove),
                    new("显示当前生效的特殊效果", HotkeyActions.TargetShowSpEffects),
                ],
                ["Utility"] =
                [
                    new("退出至标题界面", HotkeyActions.Quitout),
                    new("穿墙模式", HotkeyActions.NoClip),
                    new("死亡摄像机", HotkeyActions.EnableDeathCam),
                    new("提高穿墙速度", HotkeyActions.IncreaseNoClipSpeed),
                    new("降低穿墙速度", HotkeyActions.DecreaseNoClipSpeed),
                    new("提高游戏速度", HotkeyActions.IncreaseGameSpeed),
                    new("降低游戏速度", HotkeyActions.DecreaseGameSpeed),
                    new("切换游戏速度", HotkeyActions.ToggleGameSpeed),
                    new("启用自由摄像机", HotkeyActions.EnableFreeCam),
                    new("将摄像机移动到玩家位置", HotkeyActions.MoveCamToPlayer),
                ],
            };

            _hotkeyLookup = Hotkeys.Values
                .SelectMany(x => x)
                .ToDictionary(h => h.ActionId);
            
            stateService.Subscribe(State.Loaded, OnGameLoaded);
            stateService.Subscribe(State.OnNewGameStart, OnNewGameStart);
            stateService.Subscribe(State.NotLoaded, OnGameNotLoaded);
            stateService.Subscribe(State.Detached, OnGameDetached);
            stateService.Subscribe(State.Attached, OnAttached);

            RegisterHotkeys();
            LoadHotkeyDisplays();
        }

        private void RegisterHotkeys()
        {
            _hotkeyManager.RegisterAction(HotkeyActions.Quitout, () => _settingsService.Quitout());
        }

        #region Hotkey Binding

        private void LoadHotkeyDisplays()
        {
            foreach (var hotkey in _hotkeyLookup.Values)
            {
                hotkey.HotkeyText = GetHotkeyDisplayText(hotkey.ActionId);
            }
        }

        private string GetHotkeyDisplayText(string actionId)
        {
            Keys keys = _hotkeyManager.GetHotkey(actionId);
            return keys != null && keys.Values.ToArray().Length > 0 ? string.Join(" + ", keys) : "None";
        }

        public void StartSettingHotkey(string actionId)
        {
            if (_currentSettingHotkeyId != null &&
                _hotkeyLookup.TryGetValue(_currentSettingHotkeyId, out var prev))
            {
                prev.HotkeyText = GetHotkeyDisplayText(_currentSettingHotkeyId);
            }

            _currentSettingHotkeyId = actionId;

            if (_hotkeyLookup.TryGetValue(actionId, out var current))
            {
                current.HotkeyText = "按下快捷键...";
            }

            _tempHook = new LowLevelKeyboardHook();
            _tempHook.IsExtendedMode = true;
            _tempHook.Down += TempHook_Down;
            _tempHook.Start();
        }

        private void TempHook_Down(object sender, KeyboardEventArgs e)
        {
            if (_currentSettingHotkeyId == null || e.Keys.IsEmpty)
                return;

            try
            {
                bool containsEnter = e.Keys.Values.Contains(Key.Enter) || e.Keys.Values.Contains(Key.Return);

                if (containsEnter && _currentKeys != null)
                {
                    _hotkeyManager.SetHotkey(_currentSettingHotkeyId, _currentKeys);
                    StopSettingHotkey();
                    e.IsHandled = true;
                    return;
                }

                if (e.Keys.Values.Contains(Key.Escape))
                {
                    CancelSettingHotkey();
                    e.IsHandled = true;
                    return;
                }

                if (containsEnter)
                {
                    e.IsHandled = true;
                    return;
                }

                if (e.Keys.IsEmpty)
                    return;

                _currentKeys = e.Keys;

                if (_hotkeyLookup.TryGetValue(_currentSettingHotkeyId, out var binding))
                {
                    binding.HotkeyText = e.Keys.ToString();
                }
            }
            catch (Exception)
            {
                if (_hotkeyLookup.TryGetValue(_currentSettingHotkeyId, out var binding))
                {
                    binding.HotkeyText = "错误：无效的快捷键组合";
                }
            }

            e.IsHandled = true;
        }

        private void StopSettingHotkey()
        {
            if (_tempHook != null)
            {
                _tempHook.Down -= TempHook_Down;
                _tempHook.Dispose();
                _tempHook = null;
            }

            _currentSettingHotkeyId = null;
            _currentKeys = null;
        }

        public void ConfirmHotkey()
        {
            var currentSettingHotkeyId = _currentSettingHotkeyId;
            var currentKeys = _currentKeys;
            if (currentSettingHotkeyId == null || currentKeys == null || currentKeys.IsEmpty)
            {
                CancelSettingHotkey();
                return;
            }

            HandleExistingHotkey(currentKeys);
            SetNewHotkey(currentSettingHotkeyId, currentKeys);
            StopSettingHotkey();
        }

        private void HandleExistingHotkey(Keys currentKeys)
        {
            string existingHotkeyId = _hotkeyManager.GetActionIdByKeys(currentKeys);
            if (string.IsNullOrEmpty(existingHotkeyId)) return;

            _hotkeyManager.ClearHotkey(existingHotkeyId);
            if (_hotkeyLookup.TryGetValue(existingHotkeyId, out var binding))
            {
                binding.HotkeyText = "None";
            }
        }

        private void SetNewHotkey(string currentSettingHotkeyId, Keys currentKeys)
        {
            _hotkeyManager.SetHotkey(currentSettingHotkeyId, currentKeys);

            if (_hotkeyLookup.TryGetValue(currentSettingHotkeyId, out var binding))
            {
                binding.HotkeyText = new Keys(currentKeys.Values.ToArray()).ToString();
            }
        }

        public void CancelSettingHotkey()
        {
            var actionId = _currentSettingHotkeyId;

            if (actionId != null && _hotkeyLookup.TryGetValue(actionId, out var binding))
            {
                binding.HotkeyText = "None";
                _hotkeyManager.SetHotkey(actionId, new Keys());
            }

            StopSettingHotkey();
        }

        #endregion

        public void OnGameLoaded()
        {
            _isLoaded = true;
            if (IsStutterFixEnabled) _settingsService.ToggleStutterFix(true);
        }

        public void ApplyStartUpOptions()
        {
            _isEnableHotkeysEnabled = SettingsManager.Default.EnableHotkeys;
            if (_isEnableHotkeysEnabled) _hotkeyManager.Start();
            else _hotkeyManager.Stop();
            OnPropertyChanged(nameof(IsEnableHotkeysEnabled));

            _isStutterFixEnabled = SettingsManager.Default.StutterFix;
            OnPropertyChanged(nameof(IsStutterFixEnabled));

            IsAlwaysOnTopEnabled = SettingsManager.Default.AlwaysOnTop;

            _isDisableMenuMusicEnabled = SettingsManager.Default.DisableMenuMusic;
            OnPropertyChanged(nameof(IsDisableMenuMusicEnabled));

            _isDefaultSoundChangeEnabled = SettingsManager.Default.DefaultSoundChangeEnabled;
            OnPropertyChanged(nameof(IsDefaultSoundChangeEnabled));

            _defaultSoundVolume = SettingsManager.Default.DefaultSoundVolume;
            OnPropertyChanged(nameof(DefaultSoundVolume));

            _isHotkeyReminderEnabled = SettingsManager.Default.HotkeyReminder;
            OnPropertyChanged(nameof(IsHotkeyReminderEnabled));
        }

        private void OnGameNotLoaded() => _isLoaded = false;

        private void OnGameDetached() => _isAttached = false;

        private void OnNewGameStart()
        {
            if (!IsHotkeyReminderEnabled) return;
            if (!IsEnableHotkeysEnabled) return;

            MsgBox.Show("快捷键已启用");
        }

        public void OnAttached()
        {
            _isAttached = true;
            if (IsDefaultSoundChangeEnabled) _settingsService.PatchDefaultSound(DefaultSoundVolume);
            if (IsDisableMenuMusicEnabled) _settingsService.ToggleDisableMusic(true);
        }

        private void OpenActivateOnLaunch()
        {
            if (_activateOnLaunchWindow != null && _activateOnLaunchWindow.IsVisible)
            {
                _activateOnLaunchWindow.Activate();
                return;
            }

            _activateOnLaunchWindow = new ActivateOnLaunchWindow(_activateOnLaunchViewModel)
            {
                DataContext = _activateOnLaunchViewModel,
                Owner = Application.Current.MainWindow
            };
            _activateOnLaunchWindow.Closed += (_, _) => _activateOnLaunchWindow = null;
            _activateOnLaunchWindow.ShowDialog();
        }
    }
}
