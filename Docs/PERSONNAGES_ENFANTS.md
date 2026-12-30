# Les enfants dans le nouveau style : proposition

Validée par le créateur le 30 décembre 2026. Rien ne se voit chez les joueurs tant que `Refinement.IsOn` est faux.

- **Lot 1, visage, peau et torse : validé.** `ChildBody.Remodel` (sourcils posés, adolescents plus ronds, torse plat), `Soften` (lumière douce), `FitCollar` (col ajusté au cou), peau `peau_jeune_soin` par `Outils/Uma/enfants_soin.py`.
- **Lot 2, uniformes : validé.** `ChildBody.UniformOf` : robe à carreaux avec ou sans col blanc, chemise et short kaki, chemisier rentré et jupe à 11 cm au-dessus de la cheville, chemise et pantalon kaki. Les chaussures varient d'un élève à l'autre. Pièces et tissus : `enfants_soin.py`.
- **Lot 3, tous les jours et chaussures : fait, présenté, en attente d'un avis.** `ChildBody.EverydayOf` : robes à palmes, à soleils ou à pois, jupes en pagne baoulé, à soleils ou en jean, tee-shirts (rayures, maillot de quartier numéro 8, deux tons, étoile, Niaké, Adidou, Balance Gars, unis), shorts et jeans. Baskets, toile, lêkê, tongs, claquettes, sandales. Chaque enfant garde sa tenue, tirée de sa graine.
- Essayer une tenue pas encore dans le jeu, sur une copie du projet : `Outils/Uma/essai_enfants/person.patch`.

## Ce qui ne change pas
- Le bébé garde son modèle. Les tailles restent : 1,18 m pour l'enfant, 1,58 m pour l'adolescent.
- Les proportions de `ChildBody.cs` restent. On n'applique pas aux enfants les réglages des adultes (tête plus petite, épaules, jambes).
- Le teint, et la ressemblance avec la famille.
- Les règles : jamais dans l'amour, toujours habillés, même corps sans formes d'adulte pour les filles et les garçons.

## Ce qui change
- Peau : celle du nouveau style, sans joues creuses, sans trait d'œil et avec des lèvres plus discrètes. Lumière adoucie sur les joues et le front.
- Torse aplati, sous les vêtements comme dessus : aujourd'hui, on devine un torse d'adulte.
- École primaire : robe à carreaux bleus et blancs, ou chemise et short kaki. Collège et lycée : chemisier blanc et jupe bleue longue, ou chemise et pantalon kaki.
- Tous les jours : tee-shirts à rayures ou de marque parodiée, robes en pagne, shorts, lêkê, tongs. Fête : tunique brodée.
- Coiffures : nattes, deux boules, vanilles, chignon de nattes, dégradé, vagues.
- Ni talons, ni maquillage, ni bijoux d'adulte, ni costume croisé, ni tenue moulante.

## Dans l'ordre
1. Visage, peau et torse.
2. Uniformes.
3. Tous les jours et chaussures.
4. Fête et coiffures.

Un comparatif après chacun, et l'ancien style toujours prêt à revenir.

## À corriger pendant les lots
- Images par seconde pas mesurées sur un téléphone. Triangles, de près : 9 700 à 11 600 contre 9 200 à 13 400 avant ; de loin, 2 600 à 3 400 contre 3 200 à 3 900.
