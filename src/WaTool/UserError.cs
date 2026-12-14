namespace WaTool;

/// <summary>An error caused by input the user can fix; printed without a stack trace.</summary>
class UserError(string message) : Exception(message);

/// <summary>The key doesn't open the backup (or the backup is damaged): the guide offers to type the key again.</summary>
sealed class WrongKeyError() : UserError(S.Errors.WrongKey);
