namespace Blobbity.Player
{

// The platform's own rating prompt. The store decides whether it shows, so a request may do nothing.
internal interface IStoreReview
{
    void Request();
}
}
