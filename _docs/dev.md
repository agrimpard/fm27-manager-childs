# FM27 — enfants de l'entraîneur : notes de développement

## Objectif
Au démarrage d'une carrière, déclarer les enfants footballeurs de l'entraîneur, les avoir dans son équipe,
avec une **vraie relation dans la partie**. Partage possible, Steam Workshop facultatif.

## Environnement (relevé le 27/12/2026)
- Jeu : `C:\Program Files (x86)\Steam\steamapps\common\Football Manager 27`, appid Steam 4530370
- Version 27.2.1+2536568, Unity 6000.3.18, IL2CPP
- La base de données est dans le code natif `fm_Data\Plugins\...\game_plugin.dll` (~411 Mo)
- Fichiers de l'éditeur : `Documents\Sports Interactive\Football Manager 27\editor data\` (`.fmf`)
- FM27 n'a pas d'API de script.

## Conception envisagée (non validée)
1. **Création des enfants** : fichier de l'éditeur officiel (`.fmf`). Le jeu crée lui-même des joueurs complets.
2. **Relation** : un outil compagnon (ou un plugin BepInEx 6 IL2CPP pour une fenêtre en jeu) l'écrit
   dans la mémoire de la partie lancée.

## Source d'étude
<https://github.com/Jackhamerp24/Football-Manager-27-Editor> — éditeur en mémoire, **GPL-3.0**,
avec un profil `offsets/27.2.1+2536568-steam.json` qui correspond à la version installée.
Lu le 27/12/2026 (commit 7505f6a), jamais exécuté.

- Relation = ligne de 16 octets dans un vecteur porté par la personne (`Players/RelationEntries.cs`) :
  cible (pointeur), raison (int16 +8), genre de cible (+0xA, 3 = personne), type, valeur (+0xC, 1-100),
  drapeaux (+0xD, 0x4F = permanent), octet supplémentaire (+0xE), 0xFF en dernier.
- Type `0x01` « Likes Person » ; raisons : 0 aucune, 1 Parent, 2 Frère/Sœur, 3 Enfant, 4 Parenté
  (`App/RelationshipLabels.cs`).
- L'entraîneur humain est un objet personne (`db::HUMAN_NON_PLAYER`), donc a priori une cible possible.
- Son interface ne propose comme cible « personne » que des **joueurs hommes** : depuis un joueur,
  on ne peut pas y choisir l'entraîneur.
- Il ne crée pas de joueurs et ne change pas les noms.

## À valider (dans l'ordre)
1. **La relation apparaît-elle en jeu et survit-elle à sauvegarde + rechargement ?** (test ci-dessous)
2. Le sens à écrire : côté entraîneur (raison Enfant), côté joueur (raison Parent), ou les deux.
3. Le jeu traite-t-il cette relation comme un lien familial, ou comme une simple affinité ?
4. Peut-on écrire les noms en mémoire ? (nécessaire pour une version publiable générique)
5. Filles : vérifier le comportement avec les équipes féminines.

## Test n°1 (sans développement)
1. Copier la sauvegarde et travailler sur la copie.
2. Télécharger la dernière version de l'éditeur ci-dessus (binaire tiers non audité).
3. Charger la copie dans FM27, lancer l'éditeur.
4. Ouvrir la fiche de son entraîneur (personnel) > Relations > ajouter « Likes Person »,
   cible : un jeune joueur du club, raison « Child », valeur 100, permanent. Enregistrer.
5. Dans FM : regarder les relations des deux fiches, avancer de quelques jours, sauvegarder,
   recharger, regarder à nouveau.

## Publication
- Décision du 27/12/2026 : le Workshop n'est pas une contrainte. S'il freine, on s'en passe
  (diffusion à part, par exemple GitHub). Un plugin BepInEx avec fenêtre en jeu reste donc envisageable.
- Reprendre du code de l'éditeur étudié impose de publier l'outil sous **GPL-3.0** avec ses sources.
  Décider de la licence avant d'écrire du code.
- Ne publier aucun fichier du jeu (DLL, base de données, assemblies interop).
- Le `.fmf` contient des noms figés : chaque abonné a un entraîneur différent. Sans écriture des noms,
  chacun doit créer ses enfants dans l'éditeur (guide à fournir).
- L'outil modifie la mémoire du jeu : prévenir les utilisateurs de garder une copie de leur sauvegarde,
  et qu'une mise à jour du jeu peut le casser.

## Outil d'essai (v0.1.0, 27/12/2026)
- Arborescence : `src/ManagerChildren/` (notre code), `third_party/fm27-editor/` (sources tierces, non versionnées),
  `assets/`, `_docs/`, `dist/` (compilé, non versionné).
- Reconstituer les sources tierces :
  `git clone https://github.com/Jackhamerp24/Football-Manager-27-Editor.git third_party/fm27-editor`
  puis `git -C third_party/fm27-editor checkout 7505f6a`
- Compiler (SDK .NET 10) : `dotnet publish src/ManagerChildren -c Release -o dist`
- Lancer : `lancer.cmd`. Journal des essais : `dist/journal.log`.
- Licence : GPL-3.0 (`LICENSE`), imposée par la réutilisation de `Fm27Editor.Core`.
- Lignes écrites : type 0x01, valeur 100, drapeaux 0x4F ; raison 3 (Enfant) chez l'entraîneur,
  raison 1 (Parent) chez le joueur. Le sens de la raison est une hypothèse à vérifier en jeu.
- Limite : une personne sans aucune relation n'est pas gérée (rien n'est écrit de son côté).
- Pas encore essayé contre le jeu.

## Résultat du test n°1 (27/12/2026, 14 h 49)
- Écriture réussie des deux côtés (journal). La fiche du joueur affiche « Personnes préférées :
  <entraîneur> — Parent » : le sens de la raison est le bon.
- Pas d'écran trouvé côté entraîneur humain pour voir ses relations.
- Persistance après sauvegarde + rechargement : **pas encore confirmée**.

## Suite : transformer un jeune existant en enfant
- Demandé : prénom, nom, lieu de naissance, apparence.
- Disponible dans `Fm27Editor.Core` : date de naissance, taille, ville, nationalité, couleurs de peau et de cheveux.
- Noms (hypothèse à tester) : joueur +0x2D8 prénom, +0x2E0 nom (pointeurs vers des entrées de noms partagées),
  +0x2C8 nom complet (chaîne), +0x2E8 surnom. Réutiliser des entrées existantes (nom = celle de l'entraîneur,
  prénom = celle d'une autre personne) et vérifier que cela survit à la sauvegarde.

## Fiches (v0.2)
- Menu 5 : fiche texte pré-remplie depuis un jeune du club (`fiches/`, non versionné). Menu 6 : application.
- Noms : pointeur redirigé vers une entrée existante ; anciens pointeurs notés dans `fiches/anciens-pointeurs.log`.
- Non essayé contre le jeu : noms, ville, apparence, postes et attributs, et leur survie à la sauvegarde.

## Résultat du test n°2 (27/12/2026, 15 h 02)
- Prénom, nom, postes et attributs écrits (9/9) et **conservés après sauvegarde + rechargement**
  (capture de l'utilisateur). Le nom complet était vide sur ce joueur : rien à y écrire.
- Non vus sur la capture : ville de naissance et relation après rechargement.
- La fiche avait niveau 200 pour un potentiel 94 : l'outil le signale désormais.

## Résultat du test n°3 (27/12/2026)
- Relation conservée après rechargement ; FM affiche « Très proches » et « énormément de respect ».
- Lieu de naissance : la mémoire contient bien la ville après rechargement, mais la
  fiche en jeu affiche « France ». À comparer avec la fiche d'un coéquipier ayant une ville.
- v0.3 : « Appliquer une fiche » déclare aussi le lien ; `ville = Ville, Pays` accepté ; si le joueur de
  la fiche n'est pas au club (autre carrière), l'outil en fait choisir un. Pas encore essayé en jeu.

## Photos (v0.4)
- Menu 7 : image copiée dans `graphics/faces/manager-children/`, `config.xml` régénéré (formes `ID` et `r-ID`).
- Format non confirmé pour FM27 : à essayer. Le lieu de naissance affiché « France » est le comportement normal du jeu.

## Famille (v0.5)
- 5 fiches dans `fiches/` (`sexe`, `photo`, `photo_entraineur`) ; photos dans `_perso/` (non versionné).
- Fille : section féminine = club distinct de même nom ; elle ne peut pas jouer dans l équipe masculine.
- Certaines orthographes de prénoms sont absentes du jeu : créer une entrée de nom reste à étudier.

## Résultat du test n°4 (27/12/2026)
- Une fille (section féminine) : nom, photo, « Ville, Pays », lien « Parent », « Très proches ». Portraits confirmés.
- Elle apparaît « Observation nécessaire » (équipe non dirigée par le joueur).
- La ville s affiche donc sur les fiches ; à revoir sur celle du premier enfant créé, qui montrait « France ».

## BepInEx (installé le 27/12/2026)
- BepInEx-Unity.IL2CPP-win-x64 6.0.0-be.794 (builds.bepinex.dev), extrait dans le dossier du jeu, sans écraser de fichier.
- Désinstaller : supprimer `BepInEx/`, `dotnet/`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt` du dossier du jeu.
- Étape suivante : un premier lancement génère `BepInEx/interop/`, puis plugin à fenêtre vide.

## Plugin (v0.1)
- `src/ManagerChildren.Plugin/` (net6.0, IMGUI), copié dans `BepInEx/plugins/ManagerChildren/`.
- `dotnet build src/ManagerChildren.Plugin -c Release` puis copier `FM27.ManagerChildren.dll`.
- `Fm27Editor.Core` vise net10 : il ne se charge pas tel quel dans BepInEx (.NET 6). À régler après la fenêtre.

## Intros (plugin)
- Un patch de `ShowSplashScreens` n'est jamais appelé : `IntroSkipper` avance le lecteur de `SplashScreenController.s_instance`.
- Option `PasserLesIntros` dans `BepInEx/config/fm27.managerchildren.cfg`. Pas encore essayé en jeu.

- Fenêtre IMGUI confirmée en jeu (affichage et clics).

## Interface (v0.6)
- Fiches : `pays`, `teint`, `cheveux`, `longueur_cheveux`, `origine`, `corpulence` en toutes lettres (`Appearance.cs`).
- « Aymerik » et « Eiryk » : choisis par le père, à créer (nouvelle entrée de nom, structure à relever FM ouvert ;
  essayer d abord sur une copie de sauvegarde). En attendant, l outil garde le nom actuel et applique le reste.
- `Probe.cs` (F9) : essai UI Toolkit avec TextField, DropdownField, SliderInt. Résultat en attente.

## Exigence écran « Mes enfants » (27/12/2026)
- Liste vide au départ : nombre d enfants et prénoms libres, toutes les infos saisies en jeu. Les fiches actuelles sont des essais.
- Donc la création d un prénom inédit est indispensable, plus seulement un bonus.

- Essai du 27/12 : sauter à la fin de la vidéo d intro donne un écran noir (on accélère seulement, x8) ; `GUI.DrawTexture` n est pas disponible (« unstripping failed »).

## Prénoms (relevé du 27/12/2026)
- Entrée de nom = 0x18 octets contigus : pointeur texte, id int32 (+8), pays u16 (+0xC), 0xFFFF (+0x10).
- Prénom inédit : l outil réécrit le texte d une entrée non portée (joueurs et personnel), même pays. Survie à la sauvegarde à vérifier.
- UI Toolkit validé en jeu (saisie, liste, curseur, bouton).

## Écran « Mes enfants » (plugin 0.2.0, 27/12/2026)
- F9 : écran UI Toolkit (`Screen.cs`), liste vide au départ. Aucun bouton affiché à l'écran (demande du 27/12).
- Le plugin lance `BepInEx/plugins/ManagerChildren/tool/` : `--dossier <données> --etat` (JSON) ou `--appliquer <fiche>` (`Bridge.cs`).
- Données : `Documents/Sports Interactive/Football Manager 27/manager-children/` (`fiches/`, `photos/`, `journal.log`).
- Installation : `installer.cmd` (FM fermé). La console (`lancer.cmd`) reste disponible pour les essais.
- « Aymerik » créé et conservé après rechargement : la création de prénom est validée.
- L écran complet n est pas encore essayé en jeu. Reste : ouverture automatique au début d une carrière.

## Retours du premier essai de l écran (27/12)
- Listes déroulantes : menu ouvert = élément séparé du panneau, coloré à chaque image (`PaintMenus`).
- Saisie conservée (Actualiser, changement d enfant, F9) via `Capture()`.
- `Shortcuts.cs` : actions clavier du jeu suspendues tant que l écran est ouvert. Effet sur la saisie à vérifier.

- Les menus de `DropdownField` restaient illisibles : remplacés par `Select.cs` (bouton + liste intégrée). Relecture de la partie après « Appliquer ».
- Question ouverte : créer un joueur au lieu d en remplacer un. L éditeur étudié ne sait pas créer de joueur.

## Diffusion (27/12/2026)
- Pas d'ouverture automatique : on documente « créer la carrière, puis F9 ».
- Notice joueurs : `README.md` (installation depuis les sources ; pas de version compilée).

## Retours (27/12/2026, suite)
- Limite « 23 ans » retirée : choix arbitraire, aucune contrainte technique.
- `pays2` : seconde nationalité = ligne « Other Nationality » (code 80, « sélectionnable ») via `AddOtherNationality`. Pas encore essayé en jeu.
- Nationalités en listes ; champs chiffrés bornés à la saisie (`Screen.Limit`) ; profils de niveau (`Levels.cs`). Pas encore essayés en jeu.
- Langues : langue d'un pays = la plus parlée à 10/10 par ses joueurs ; 10 pour la nationalité, 8 pour la seconde (ajout, rien de retiré).
- Écran en onglets ; postes cochés sur un terrain (principal 20, cochés 18, autres 1) ; recherche dans les listes de plus de 20 choix. Pas encore essayé en jeu.
- Première application (pas encore de lien « Parent » vers l'entraîneur) : retrait des types 0x01-0x04, des autres nationalités (si `pays`/`pays2` saisis) et des langues hors nationalités. Les relations des autres personnes vers l'ancien joueur ne sont pas touchées.
- Frères/sœurs : « Likes Person » raison 2 dans les deux sens, avec les enfants d'autres fiches déjà liés à l'entraîneur. Pas encore essayé en jeu.
- Application globale (`--appliquer-tout`) : toutes les fiches contrôlées à l'écran, puis écrites une à une dans la même session ; plus d'application par enfant à l'écran. Pas encore essayé en jeu.
- 27/12 : Emma gardait la nationalité de l'ancien joueur (déjà liée avant le nettoyage). Les autres nationalités sont désormais alignées sur la fiche à chaque application, avec les langues si l'une est retirée. « Enregistrer » porte sur toutes les fiches.
- Fiches communes aux carrières : à chaque lecture, un joueur du club déjà lié (« Parent ») et de même prénom est repris pour la fiche ; l'application refuse un joueur absent de la partie.
- Champ `club` (vide = club de l'entraîneur) pour tout enfant ; `--etat <clubs…>` liste les joueurs de ces clubs et les enfants déjà liés où qu'ils soient. Pas encore essayé en jeu.
