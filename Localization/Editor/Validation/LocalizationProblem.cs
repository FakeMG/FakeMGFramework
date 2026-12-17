using Object = UnityEngine.Object;

namespace FakeMG.Localization.Editor
{
    /// <summary>One reason the game could show the wrong text, with the asset to select when it is logged.</summary>
    public readonly struct LocalizationProblem
    {
        public string Message { get; }
        public Object Context { get; }

        public LocalizationProblem(string message, Object context)
        {
            Message = message;
            Context = context;
        }

        public override string ToString() => Message;
    }
}
