namespace ClamGauge.Tests;

using Microsoft.Maui;
using Microsoft.Maui.Animations;
using Microsoft.Maui.Dispatching;

internal sealed class TestViewHandler : IViewHandler
{
    public bool HasContainer { get; set; }

    public object? ContainerView => null;

    public object? PlatformView => null;

    public IView? VirtualView { get; private set; }

    IElement? IElementHandler.VirtualView => VirtualView;

    public List<Animation> Animations { get; } = [];

    public int Invalidations { get; private set; }

    public IMauiContext? MauiContext { get; }

    public TestViewHandler()
    {
        MauiContext = new TestMauiContext(Animations);
    }

    public Size GetDesiredSize(double widthConstraint, double heightConstraint) => Size.Zero;

    public void PlatformArrange(Rect frame)
    {
    }

    public void SetMauiContext(IMauiContext mauiContext)
    {
    }

    public void SetVirtualView(IElement view) => VirtualView = (IView)view;

    public void UpdateValue(string property)
    {
    }

    public void Invoke(string command, object? args = null)
    {
        if (command == "InvalidateSurface")
        {
            Invalidations++;
        }
    }

    public void DisconnectHandler()
    {
    }

    private sealed class TestMauiContext(List<Animation> animations) : IMauiContext, IServiceProvider
    {
        private readonly TestDispatcher dispatcher = new();
        private readonly TestAnimationManager animationManager = new(animations);

        public IServiceProvider Services => this;

        public IMauiHandlersFactory Handlers => throw new NotSupportedException();

        public object? GetService(Type serviceType)
        {
            if (serviceType == typeof(IDispatcher))
            {
                return dispatcher;
            }

            return serviceType == typeof(IAnimationManager) ? animationManager : null;
        }
    }

    private sealed class TestDispatcher : IDispatcher
    {
        private readonly int threadId = Environment.CurrentManagedThreadId;

        public bool IsDispatchRequired => Environment.CurrentManagedThreadId != threadId;

        public bool Dispatch(Action action)
        {
            action();
            return true;
        }

        public bool DispatchDelayed(TimeSpan delay, Action action) => throw new NotSupportedException();

        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
    }

    private sealed class TestAnimationManager(List<Animation> animations) : IAnimationManager
    {
        public ITicker Ticker { get; } = new TestTicker();

        public double SpeedModifier { get; set; } = 1;

        public bool AutoStartTicker { get; set; }

        public void Add(Animation animation) => animations.Add(animation);

        public void Remove(Animation animation) => animations.Remove(animation);
    }

    private sealed class TestTicker : ITicker
    {
        public bool IsRunning { get; private set; }

        public bool SystemEnabled => true;

        public int MaxFps { get; set; } = 60;

        public Action? Fire { get; set; }

        public void Start() => IsRunning = true;

        public void Stop() => IsRunning = false;
    }
}
