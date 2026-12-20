namespace VolcanoPrincessHelper
{
    internal static class InputPatch
    {
        internal static bool AllowPointer() => !Plugin.BlockPointer;
        internal static bool AllowKeyboard() => !Plugin.BlockKeyboard;

        // Keep draining queued dialogue. Only the showingChat branch polls Ctrl/Space.
        // SkipToNextChat is guarded separately so its caller still clears isWaitingForChat.
        internal static bool AllowChatUpdate(bool ___showingChat) => !___showingChat || AllowKeyboard();
    }
}