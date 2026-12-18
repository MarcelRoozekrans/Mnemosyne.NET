# Changelog

## [1.2.3](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v1.2.2...v1.2.3) (2026-12-18)


### Bug Fixes

* build with the strict analyzer set of the other products ([94952b9](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/94952b90ab799f271f1ec62fcbc3eddafb3686e5))

## [1.2.2](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v1.2.1...v1.2.2) (2026-12-12)


### Bug Fixes

* **deps:** align the dependency set on AI.Sentinel 7 and Results 2 ([bb431de](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/bb431de707eff1d6a65d119cd4bd90704f033f32))
* **deps:** split runtime packages and Npgsql per target framework ([617e392](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/617e392ae7989cefe62448dfd4e708c6e43b54b1))

## [1.2.1](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v1.2.0...v1.2.1) (2026-11-16)


### Bug Fixes

* embed PDBs so Go to Definition shows the package source ([0cb04c8](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/0cb04c8994952c90d6ad78256d0b82fe6306025c))

## [1.2.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v1.1.0...v1.2.0) (2026-11-11)


### Features

* add net11.0 target ([8b68cb6](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/8b68cb698199cd9158431afd2e126abb488c3ec3))

## [1.1.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v1.0.0...v1.1.0) (2026-11-07)


### Features

* explore new versions of a lineage with Thompson sampling ([5f8d81f](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/5f8d81f0af7138f4850d17d4fe5616586350944e))
* return one variant per lineage with AddMnemosyneVariantSelection ([9b553cb](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/9b553cb5c815838a2420cd9803b0f23e612e276a))

## [1.0.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.9.0...v1.0.0) (2026-11-07)


### ⚠ BREAKING CHANGES

* make the capture and suggestion helpers internal
* make the validation and limit helpers internal
* Check, EvaluationLimits and ReasonletGraphLimits are no longer public.

### Miscellaneous Chores

* prepare 1.0.0 ([#86](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/86)) ([82abd4e](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/82abd4ebcbf805e3df544bdbcbfe5d7ec955c7d3))


### Code Refactoring

* make the capture and suggestion helpers internal ([3a5d30e](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3a5d30e032f3acd05e307a84a24ba2e528ed8ea6))
* make the validation and limit helpers internal ([3a5d30e](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3a5d30e032f3acd05e307a84a24ba2e528ed8ea6))
* rename the subject run listing to ListSubjectExecutionsAsync ([3a5d30e](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3a5d30e032f3acd05e307a84a24ba2e528ed8ea6))

## [0.9.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.8.1...v0.9.0) (2026-11-07)


### Features

* read everything a subject owns through the store port and facade ([aae1bdf](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/aae1bdf6dd57518e1a3a9f1168f5ef971f610344))

## [0.8.1](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.8.0...v0.8.1) (2026-11-06)


### Bug Fixes

* fail closed when a Sentinel scan is incomplete ([#74](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/74)) ([3c59d29](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3c59d29d11d61d48b747c02d45a784fab14ed1b3))

## [0.8.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.7.0...v0.8.0) (2026-11-06)


### ⚠ BREAKING CHANGES

* ReasonletCandidate, ReasonletMatch and ReasonletEvidence are init-only records without a positional constructor or Deconstruct, and LineageId is a required member, so a store or selector outside this repo that builds them must set it.
* ReasonletReceipt, ReasonletRunReceipt, ReasonletReview and ReasonletStoreEntry are init-only records without a positional constructor or Deconstruct. ReasonletPromptFormatter and the generated Sentinel service registration are internal.

### Features

* report the lineage of each recalled Reasonlet, phase 4.2 ([df0fcf2](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/df0fcf2b795407d585f4b37f1b448c29f49087ae))


### Continuous Integration

* run BenchmarkDotNet benchmarks for ranking, middleware and search in CI, phase 4.3 ([df0fcf2](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/df0fcf2b795407d585f4b37f1b448c29f49087ae))

## [0.7.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.6.1...v0.7.0) (2026-11-05)


### Features

* phase 3.6 — Agent Framework context provider ([#54](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/54)) ([727b534](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/727b53483d425972caaef4096ef25bcffe673d54))

## [0.6.1](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.6.0...v0.6.1) (2026-11-04)


### Bug Fixes

* follow-ups from the ci-baseline adoption ([#51](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/51)) ([4e41b18](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/4e41b181139dcc7875b32b25d267360c3765116a))

## [0.6.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.5.0...v0.6.0) (2026-11-04)


### Features

* phase 3.5 — UseReasonlets middleware and find_procedure tool ([#48](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/48)) ([4363157](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/43631575874a19a22afb575b74703b791470484d))

## [0.5.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.4.0...v0.5.0) (2026-10-31)


### Features

* phase 3.4 — AI.Sentinel adapter ([#30](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/30)) ([04a2599](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/04a2599698db68a1cfc593c50331f2e070176c50))

## [0.4.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.3.0...v0.4.0) (2026-10-30)


### ⚠ BREAKING CHANGES

* IReasonletStore and IReasonletMemory gain ApproveAsync, RejectAsync and ListPendingAsync, and ReasonletStoreEntry gains a last positional member, ReviewRequired, defaulting to false. A custom store or memory implementation must add the three members.

### Features

* phase 3.3 — human review gate ([#28](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/28)) ([fd2eed8](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/fd2eed8b73ef8118c8cb3d35133f95235694d53f))

## [0.3.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.2.0...v0.3.0) (2026-10-30)


### Features

* phase 3.1 — capture a Reasonlet from a chat transcript ([#25](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/25)) ([b7b756d](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/b7b756d919777bc5c63d3a643f7acc0a6cf7eb1f))
* phase 3.2 — capture guard before remembering ([#27](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/27)) ([b338ac5](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/b338ac5bcb0f2190dd6489585dd595d55d026392))

## [0.2.0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/compare/v0.1.0...v0.2.0) (2026-10-28)


### ⚠ BREAKING CHANGES

* ReasonletMatch gains a required third positional member, Evidence, so a custom IReasonletSelector must supply it. ReasonletMetrics gains two positional members, JudgedRuns and JudgedSuccesses, so positional deconstruction takes six values and a custom IReasonletStore must be recompiled and must fill both counters. Rankings of runs without an evaluator or human verdict change on upgrade; set AgentVerdictWeight to 1 for the previous rate. Migration 0003 needs a stop-the-world upgrade.

### Features

* print Reasonlet and execution ids as their bare GUID ([#19](https://github.com/MarcelRoozekrans/Mnemosyne.NET/issues/19)) ([2cc21ee](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/2cc21ee84b539f03385b7b0a388d0663dcd9d9b1))
* trust-weighted success rate and the evidence behind each recall match ([cdc8905](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/cdc89055077170038403d0420f804d05a8eb66a3))

## 0.1.0 (2026-10-28)


### Features

* add PruneAsync with run-record retention ([0a67cd9](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/0a67cd95a2490983b52061b993687a23612e9b5d))
* add the chat-model evaluator ([3eebdb9](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3eebdb9982bf69e05bcc225445fea390f0c257d3))
* add the default Reasonlet selector ([087d5fb](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/087d5fb0530c70405894a17e58384e3354c1e5c6))
* add the evaluator contract, ReasonletRun and the feedback verdict ([88da4ec](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/88da4ec6d02dc106176eda0f12c00e5ff238b4c3))
* add the IReasonletMemory facade and AddMnemosyne ([6fade0a](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/6fade0ad3f715f8782916960f154f2d6078788f2))
* add the Minos.NET evaluator ([7b9331f](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/7b9331f12744f3b8997cb0053785428162ba0a7c))
* add the store-and-recall sample ([f0a2522](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/f0a25220210db73219ece22613e6984ddef5a2c1))
* AOT-safe graph JSON serializer ([adfcf6c](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/adfcf6cce6162e12df2f1f0b2d2bb8634bf6d3f6))
* atomic RememberAsync and GetAsync on PostgreSQL ([eb1ccd5](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/eb1ccd519d3f0f5bd150b4bf96fe41c790e7be69))
* back off between prune retries and always finish a commit ([e70d6d4](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/e70d6d41c367e165e3b82e99c0c638afc8e3bed5))
* canonical graph content hash ([018da68](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/018da68edfd5aa364d514c633b743c31146dbcd2))
* capture, query, receipt and erasure records ([69e8066](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/69e8066cdd1360ff239cfcc148ff7f0ac365097c))
* carry parent metrics and last execution in search candidates ([0f78350](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/0f783505a5d094d5d7ed7156ef4aa6b8e8005973))
* degrade recall instead of failing on a lost extractor or embedding ([4b48fb1](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/4b48fb1989d6f3a40ad80834a33ec862539892ae))
* derive the version lineage from parent links ([8a083d9](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/8a083d9f690fca241c74e3f043804be784ac6818))
* distrust an out-of-range Minos probability and treat Disposed as unavailable ([0217f1f](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/0217f1fcd6d4e03dae8f98d4e956bec0513e2a55))
* drop a NaN similarity at the selector's cut-off ([3eef6b5](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3eef6b5bee50edcf5c87e49c6651de852288f45d))
* emit evaluation telemetry ([a2e7d52](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/a2e7d528be33663a0fa25664cd4c28f987bb4f75))
* emit OpenTelemetry signals from the store ([82750a3](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/82750a3fe8fea9d38952ea17da318ed0a5fef594))
* emit recall telemetry from the facade ([b3a6638](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/b3a66382c5440b9e3e5f91d9ccce74e47598f0f6))
* erase by scope or subject on PostgreSQL ([6d15987](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/6d1598711070f5ce180503cc87e2a1a6134ccfd3))
* erase deep lineages in linear time ([661b566](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/661b5668448bb91894cb779c7cbf5881eaa8dda2))
* expose the store's embedding dimension and check it in the facade ([106954c](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/106954c464c693ee627764dc718385694366a795))
* index the lineage columns of reasonlets ([45354b2](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/45354b2c56a59ee86ba871f5b6b7035622ba3dc0))
* inherit a parent's success rate upward only ([4c72590](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/4c725909346b0e8e64d18d0de21b3d19ddd74249))
* IReasonletMemory facade and store, selector and intent ports ([c31d81c](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/c31d81c602769756965036cf023e69208eaeda9f))
* iterative HNSW scans so scoped search returns its full limit ([1d24d74](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/1d24d740e8fe2345165bf5bef00d85906b6c2abe))
* judge runs through the evaluator inside the record call ([d13991a](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/d13991a9333834ef283b4987a54a8f6c7ef34931))
* keep no erased run time in the metrics after an erase ([cdbff7f](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/cdbff7fd1b991a9da665cb84f09a42bd9efb9381))
* lock prune batches with SKIP LOCKED ([0e81a65](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/0e81a65e620945bf67f2dfef92a37f1c4dac1900))
* lock the ancestor path so concurrent erases cannot split a lineage ([4ca44f3](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/4ca44f3de055be175cc2e3b4d2795de8c9cd4ca1))
* make the PostgreSQL store depend on Abstractions only ([559b2df](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/559b2dfe1c7b9dddf0b4e3b91216e851a0ff91af))
* make the validation helpers public API ([1f78658](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/1f78658ed4eacea509c301088e78a948bfb7e1d3))
* map resource, timeout, read-only and lock-timeout errors ([278c81f](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/278c81fd7e0a04d084ef99c15043d04eab397051))
* minimal Reasonlet graph and definition records ([41bf7e3](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/41bf7e34b1e8380a12b04656ba02d074dccb5eb6))
* observe every abandoned judge task and test the real wait ([445a669](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/445a669e5b7de53c0284e96db3d92cf5025dc1a9))
* phase 1.2 public abstractions contract ([cbf4679](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/cbf46799bf4adb254f5d69d7c07b97db1884566a))
* phase 1.3 graph JSON schema v1 ([9a01dbf](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/9a01dbfacca693daea2b98bcf2a845f64c4228f5))
* phase 1.4 PostgreSQL + pgvector store ([53d8717](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/53d87176655271a94a05d3e0f3248c944304842b))
* phase 1.5 — telemetry and retention ([fe050fa](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/fe050fa756494f31ffbf6146f1ef4d87597dd5d6))
* phase 1.6 — selector and ranking ([3ab80a0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3ab80a034fd9926cc939255cefce898763887a08))
* phase 1.7 — docsite skeleton and first sample ([827854c](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/827854c1900f1d363b61e8dd6f816ef93dac9478))
* phase 2.2 — Minos.NET evaluator ([f07d699](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/f07d6992a8f395107ca73c838c64df749ad71c75))
* phase 2.3 — chat-model evaluator ([6db1d63](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/6db1d63983e43bfe4d281249d795a1744fc337f7))
* PostgreSQL schema migrations and dimension setup ([8cc7928](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/8cc7928e547b027c575656ae35dcbad5b04ca071))
* PostgreSQL store options, error mapping and lineage versions ([8693a6d](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/8693a6de14edc87aed5885d5ba2d6c79424d3390))
* prune idle lineages ([7ce8b5e](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/7ce8b5e54f3cd228e66e9887848a25a1f4ca6ba7))
* publish reasonlet graph JSON Schema v1 ([c1f8d12](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/c1f8d1278b84363b853cf2e04117de83ff91067f))
* Reasonlet ids, errors and validation helpers ([e669c31](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/e669c318e6700a08829da6847735124fac5afe62))
* record executions and feedback on PostgreSQL ([a85f578](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/a85f578f8d14797a48dc03635ca8e366dcded42a))
* refuse embeddings without a cosine norm ([4667e40](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/4667e40fe09b334810be9116bcbe3c51c10897f2))
* register the chat-model evaluator ([941971c](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/941971c2d66d1d8f3772ec201434ca9ea9954c01))
* register the Minos evaluator ([8eb91ee](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/8eb91ee3d6e41f11d66e76cad76021272a69f6cf))
* register the PostgreSQL store and smoke it under AOT ([2ef685d](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/2ef685de42e06d77857fa497610d8608331f130f))
* reject HnswEfConstruction below twice HnswM at construction ([84aece0](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/84aece05626a790d5ac3b1ac95b592cace4888c8))
* return the verdict from record and remember, with a judge timeout ([8ce06a7](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/8ce06a73e80d825b430c6774395deae9d1b17db0))
* scope-consistent foreign keys and transactional metrics counters ([c5b105c](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/c5b105c3d718b91a3b3ed8d2568e2650c7f1ba8b))
* scope, provenance, outcome, feedback and score records ([f767acc](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/f767acc732bd2716643de44abbe71e5341f48096))
* scoped pgvector search with execution metrics ([e16fbd9](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/e16fbd93fbcb067e91487a44f92f6010c6ec0946))
* stop waiting for a judge when its timeout expires ([7e9c1e6](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/7e9c1e64ad832a32985f5761384e8dac0c3bb6d7))
* store run verdicts and keep counters on the effective success ([3f55291](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3f55291f563ba553bd96c46a056ed61637265355))
* tag every feedback verdict with its source ([3672d6e](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/3672d6ee1cdfc35e8b4e83e494fa9c3d1f6ada4b))
* tag the SQLSTATE of a propagating database exception ([40858bb](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/40858bb82a6d334a9c80c94de341db628fab928f))
* track last execution and subtract erased runs from counters ([86e64fc](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/86e64fccb66c03852a55ef6e353a3f4da14f10cc))
* turn JIT off in the search and erase transactions ([9ac52e2](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/9ac52e26dae719e19d8faedbe3a28d5418d60e6b))
* v1 graph validation rules and limits ([2311731](https://github.com/MarcelRoozekrans/Mnemosyne.NET/commit/23117312906f28b8328ff8bbdc256534cc296877))
