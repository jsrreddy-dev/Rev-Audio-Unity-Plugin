# Install

Needs Unity 6000.0 or newer. There are two ways. Pick one.

| | Git link | Package file |
|---|---|---|
| Good for | Easy updates | No Git needed |
| Needs [Git](https://git-scm.com/downloads) | Yes | No |
| Updating | One click | Download and import again |
| Demo | Imported from the Package Manager | Comes with the file |

## Git link

1. Install [Git](https://git-scm.com/downloads) if you don't have it, then restart Unity Hub and Unity.
2. In Unity, open **Window > Package Manager**. In newer versions it is **Window > Package Management > Package Manager**.
3. Click **+** in the top left corner, then **Install package from git URL**.
4. Paste this and click **Install**:

```
https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin.git
```

To stay on one exact version, add it to the end:

```
https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin.git#v0.1.0
```

To get the demo, select **Rev Audio** in the Package Manager, open **Samples**, and click **Import** next to **Demo**.

To update, select **Rev Audio** in the Package Manager and click **Update**. If you added a version to the end of the link, install again with the new one.

## Package file

1. Download **RevAudio-0.1.0.unitypackage** from the [latest release](https://github.com/jsrreddy-dev/Rev-Audio-Unity-Plugin/releases/latest).
2. In Unity, choose **Assets > Import Package > Custom Package** and pick the file. Or double-click the file while your project is open.
3. Leave everything ticked and click **Import**.

It goes into the **Packages** part of the Project window, under **Rev Audio**. The demo goes into *Assets/Samples/Rev Audio*.

To update, close Unity, delete the folder *Packages/com.jsrreddy.rev-audio* from your project, and import the new file. Your own cars are in *Assets*, so they stay.

## Check that it works

Choose **Help > Rev Audio Guide**. If this guide opens, Rev Audio is installed. Next, [hear your first car](index.md#1-hear-a-car).

## Remove it

- **Git link:** select **Rev Audio** in the Package Manager and click **Remove**.
- **Package file:** close Unity and delete the folder *Packages/com.jsrreddy.rev-audio* from your project.
