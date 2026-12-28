# FM27 — Mes enfants

Un mod pour Football Manager 27 : déclare les enfants footballeurs de ton entraîneur, ils jouent dans ton club
avec un **vrai lien familial** dans la partie.

Chaque enfant **remplace un joueur** du club, que tu choisis : il prend son identité (prénom, nom,
naissance, physique, niveau, postes, attributs, photo). Aucun joueur n'est ajouté à l'effectif.

Projet amateur, sans lien avec Sports Interactive ni SEGA.

## À lire avant

- Le mod **modifie la mémoire du jeu en cours**. Garde une copie de ta sauvegarde.
- Prévu pour Windows, version Steam **27.2.1+2536568**. Une mise à jour du jeu peut le faire cesser de fonctionner.

## Installation

### 1. Ce qu'il faut

- [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) (ou `winget install Microsoft.DotNet.SDK.10`)
- [Git](https://git-scm.com/download/win)
- BepInEx 6 : `BepInEx-Unity.IL2CPP-win-x64`, build 794, sur [builds.bepinex.dev](https://builds.bepinex.dev/projects/bepinex_be)

### 2. BepInEx

1. Ferme FM27.
2. Extrais le zip de BepInEx dans le dossier du jeu (celui qui contient `fm.exe`), par défaut
   `C:\Program Files (x86)\Steam\steamapps\common\Football Manager 27`.
3. Lance FM27 une fois, attends le menu principal, puis quitte. Ce premier lancement peut prendre plusieurs
   minutes et demande une connexion internet.

### 3. Le mod

Dans le dossier des sources du mod, récupère la bibliothèque dont il dépend :

```
git clone https://github.com/Jackhamerp24/Football-Manager-27-Editor.git third_party/fm27-editor
git -C third_party/fm27-editor checkout 7505f6a
```

Puis, FM27 fermé, lance `installer.cmd`. Il doit afficher « Installe. ».

Si le jeu est ailleurs : `installer.cmd "D:\chemin\vers\Football Manager 27"`.

## Utilisation

1. Crée ta carrière (ou charge une copie d'une carrière existante). L'entraîneur doit avoir un club.
2. Au premier écran de la carrière, appuie sur **F9**.
3. Clique sur **+ Ajouter un enfant**.
4. Remplis la fiche (dans les longues listes, tape les premières lettres). Il faut au minimum le **prénom** et le **joueur remplacé**. Un champ vide ou
   « (inchangé) » garde la valeur du joueur remplacé.
   Les boutons **Débutant** à **Prodige** remplissent niveau, potentiel et attributs selon le poste principal ;
   les autres postes maîtrisés se cochent sur le terrain ;
   chaque valeur reste modifiable.
5. Ajoute et remplis de la même façon les fiches des autres enfants.
6. Quand toutes les fiches sont prêtes, clique sur **Appliquer tous les enfants**, attends le message de fin,
   ferme avec **F9**, puis **sauvegarde la partie**.

Certains changements (les photos notamment) n'apparaissent qu'après avoir rechargé la sauvegarde.

« Enregistrer les fiches » les garde toutes, sans toucher à la partie. 

### Réutiliser les fiches dans une autre carrière

Les fiches sont communes à toutes tes carrières. Dans la nouvelle : **F9**, vérifie le joueur remplacé de chaque
enfant (et son nom, si l'entraîneur en a changé), puis « Appliquer tous les enfants ». En revenant sur une
carrière où tes enfants existent déjà, le mod les reconnaît à leur prénom et reprend leurs joueurs.

### Photos

Dépose tes images (PNG ou JPG) dans :

```
Documents\Sports Interactive\Football Manager 27\manager-children\photos
```

Dans l'écran, « Ouvrir le dossier des photos », déposes-y tes images (enfants et entraîneur), clique sur
« Actualiser », puis choisis-les dans la section Photos.

## Ce qu'il faut savoir

- **Club et joueur remplacé** : ton club par défaut, ou n'importe quel autre ; puis n'importe quel joueur de ce club.
- **Passé du joueur remplacé** : à la première application, ses affinités (personnes et clubs) et ses
  langues sont effacées. Ses autres nationalités le sont dès que la fiche en indique. L'enfant parle la langue de ses nationalités.
- **Filles** : elles jouent dans une équipe féminine, la section de ton club ou un autre club si elle n'existe pas.
  Tu ne la diriges pas, et une fille ne peut pas jouer dans l'équipe masculine.
- **Prénom** : libre. S'il n'existe pas dans le jeu, le mod le crée.
- **Nom** : celui de l'entraîneur, ou un nom déjà porté par un joueur du jeu. Sinon le nom actuel est conservé.
- **Ville** : elle doit exister dans le jeu, écrite de la même façon.
- **Niveau** : évite un niveau actuel supérieur au potentiel.
- **Photos** : elles sont liées au numéro du joueur et s'affichent donc dans **toutes** tes sauvegardes.
- **Lien familial** : il apparaît sur la fiche de l'enfant (« Personnes préférées : … — Parent »).
- **Frères et sœurs** : tous les enfants sont liés entre eux, filles comprises.
- Tant que l'écran est ouvert, les raccourcis clavier du jeu sont désactivés.
- Le mod **accélère les vidéos d'introduction**. Pour l'éviter : `PasserLesIntros = false` dans
  `BepInEx\config\fm27.managerchildren.cfg`.

## En cas de problème

| Problème | Solution |
|---|---|
| F9 ne fait rien | Vérifie que `BepInEx\plugins\ManagerChildren` existe, puis consulte `BepInEx\LogOutput.log`. |
| « Charge une carrière… » | Attends que la carrière soit ouverte, puis clique sur « Actualiser ». |
| Le jeu ne démarre plus | Renomme `winhttp.dll` en `winhttp.dll.off` dans le dossier du jeu : le mod est désactivé. |
| `installer.cmd` échoue | FM27 doit être fermé, et les étapes 2 et 3 faites. |

Le détail de ce qui a été écrit dans la partie est dans
`Documents\Sports Interactive\Football Manager 27\manager-children\journal.log`.

## Désinstallation

Dans le dossier du jeu, supprime `BepInEx`, `dotnet`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`
et `changelog.txt`.

Tes fiches et photos restent dans `Documents\Sports Interactive\Football Manager 27\manager-children\`, les portraits
installés dans `…\graphics\faces\manager-children\`. Les sauvegardes déjà modifiées le restent.

## Licence

GPL-3.0 (voir `LICENSE`). Utilise `Fm27Editor.Core` de
[Football-Manager-27-Editor](https://github.com/Jackhamerp24/Football-Manager-27-Editor).
