# The two repositories

| Repository | Holds |
| --- | --- |
| `Gor903/Curlaway-game` (this one) | the code, tests, build workflows and the privacy page's source |
| `Gor903/Curlaway` (public) | the privacy page, store pictures, and this repository as the `game` submodule |

`Gor903/Curlaway` keeps the old name because both store listings and the game link to
`gor903.github.io/Curlaway/privacy/`, and the App Store support link is its Issues page.
Never rename it, make it private, turn its Pages off or turn its Issues off.

Edit the privacy page here, in `docs/privacy/`. `publish.yml` copies it over on a merge to
main; the copy in `Curlaway` is overwritten. Store pictures are kept only in `Curlaway`.

`publish.yml` needs a deploy key: the public half added to `Curlaway` with write access, the
private half stored here as the secret `PUBLIC_DEPLOY_KEY`. Without it the workflow only warns.

This repository can be made private. It then has a limited number of free CI minutes, and
macOS runners use them about ten times as fast as Linux ones.
