# Exercise catalog seed: source and licence

`exercises.json` in this directory is derived from the free-exercise-db data set.

- Source: https://github.com/yuhonas/free-exercise-db
- File: `dist/exercises.json` at commit `f00c92c7dcf1216a928a52c3706c7ce8e2f71ed5`
- Upstream file sha256: `5bb747e3fc658f095a60dcbf6d53c96627acdcc6ffb6fffde86f7e26995d40bf`
- Licence: the Unlicense (public domain dedication), as declared by the upstream repository.

## Changes from upstream

The `images` field was removed from every record. Nothing else was changed: the records keep the
upstream order, keys and values.

The file is embedded in the Infrastructure assembly as the manifest resource
`DMFitness.Infrastructure.Persistence.Seed.exercises.json` and read by `ExerciseSeeder` when the
database is migrated or created.

## Updating

Download `dist/exercises.json` at the new commit, check its sha256, remove the `images` key from
every record, and update the commit and hash above.
