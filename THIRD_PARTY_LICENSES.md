# 외부 리소스 및 라이선스 안내 (Third-party licenses)

이 문서는 동양 판타지 2D 액션 RPG의 외부 리소스 출처 및 관련 이용 조건을 정리한 것입니다. 프로젝트는 개인 학습 및 비상업적 포트폴리오 목적으로 공개됩니다. 모든 제3자 리소스에 대한 별도의 재배포 허가를 선언하는 문서가 아닙니다. 원본 라이선스 및 해당 리소스 취득·생성 시 적용된 약관이 우선합니다.

## 1. AI 생성 리소스

| 서비스 | 사용 리소스 | 공식 안내 및 조건 |
|---|---|---|
| OpenAI ChatGPT | 캐릭터·배경·UI 이미지, 스프라이트 등 | [OpenAI 이용약관](https://openai.com/policies/terms-of-use/). 생성 결과물의 이용은 법률상 인정되는 권리 및 제3자 권리 제한에 따릅니다. |
| ElevenLabs (elevenlabs.io) | 음성 및 내레이션 | [공개 관련 공식 안내](https://elevenlabs.io/docs/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform). 무료 플랜 생성물은 비상업적 이용에 한하며 공개 시 콘텐츠 제목에 elevenlabs.io 또는 11.ai를 표시해야 합니다. |
| Treblo | 배경음악 | [공식 이용약관](https://treblo.com/tos/)의 Output 조항 참조. 생성 당시 약관, 입력 자료 및 제3자 권리를 확인해야 합니다. |
| Kling AI | 컷신 영상 | [공식 이용약관](https://kling.ai/docs/user-policy). 생성물의 브랜드 표시 및 이용 범위에 관한 조건을 준수해야 하며, 생성 당시 요금제와 약관에 따른 확인이 필요합니다. |

AI 서비스별 표기는 프로젝트 제작자 안내에 근거하며 개별 파일의 생성 이력·당시 계정 플랜 전체가 검증된 것은 아닙니다. ElevenLabs 무료 생성 음성의 제목 표기 및 Kling AI 영상의 워터마크·화면 또는 제목에 표시되는 출처는 README 고지와 별도로 확인해야 합니다. 원본 음악·효과음·참조 이미지 등 외부 입력 자료가 있다면 별도의 이용 권한 확인이 필요합니다.

## 2. 폰트

| 폰트 | 저장소 내 위치 | 라이선스 / 출처 |
|---|---|---|
| Dokdo Regular | `Assets/_Project/Fonts/` | Copyright (c) 2005-2017 FONTRIX. All Rights Reserved. / [OFL 1.1 원문](licenses/Dokdo-OFL.txt) · [배포처](https://github.com/google/fonts/tree/main/ofl/dokdo) |
| Gowun Batang Regular / Bold | `Assets/_Project/Fonts/`, `Assets/_Project/Resources/Admin/` | Copyright 2021 The Gowun Batang Project Authors / [OFL 1.1 원문](licenses/GowunBatang-OFL.txt) · [배포처](https://github.com/google/fonts/tree/main/ofl/gowunbatang) |
| DNFBitBitv2 (던파 비트비트체 v2) | `Assets/_Project/Fonts/DNFBitBitv2SDF32 SDF 1.asset` | [네오플 저작권 안내](licenses/DNFBitBitv2-NOTICE.txt) · [공식 글꼴 라이선스](https://df.nexon.com/data/font/dnfbitbitv2) |
| Liberation Sans (TextMesh Pro) | `Assets/TextMesh Pro/Fonts/` | SIL OFL 1.1 / [기존 원본 고지](Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt) |

OFL 폰트는 해당 원문과 저작권 고지를 유지해야 합니다. 폰트 소프트웨어를 다른 라이선스로 재허가하지 않으며, 변경본에는 OFL의 Reserved Font Name 조건 등도 적용됩니다. DNFBitBitv2는 OFL이 아닌 네오플 자체 라이선스입니다. 원본 그대로의 배포 및 저작권 안내를 동반한 번들·임베딩은 허용되지만 임의 수정은 제한되므로, 현재 SDF 변환 자산을 공개 저장소에서 재배포하는 범위는 권리자에게 별도로 확인하는 것이 필요합니다.

## 3. 외부 라이브러리 및 도구

- **DOTween (무료 버전)**: Copyright (c) 2014-2026 Daniele Giardini - Demigiant. [공식 라이선스](https://dotween.demigiant.com/license.php) · [개발사 저장소의 라이선스 안내](licenses/DOTween-LICENSE.txt) · [프로젝트에 포함된 원본 readme.txt](Assets/Plugins/Demigiant/DOTween/readme.txt). 원본 코드의 재배포 시 원래 저작권 고지, 면책 조항, readme.txt를 보존해야 하며 수정본의 소스 재배포는 제한됩니다. DOTween Pro에는 별도 조건이 적용됩니다. 포함된 파일의 원본과의 일치 여부는 별도 확인 대상입니다.
- **Unity 및 Unity Package Manager 패키지**: [Packages/manifest.json](Packages/manifest.json)에 등록된 패키지는 각 제공자의 라이선스에 따릅니다. Unity Asset Store의 일반 에셋은 원본 재배포 권한이 없을 수 있으므로 [Unity Asset Store 약관](https://unity.com/legal/as-terms)을 확인해야 합니다.
- **TextMesh Pro**: `Assets/TextMesh Pro/`에 포함된 Unity 관련 기본 리소스 및 폰트는 해당 라이선스를 따릅니다. Liberation Sans 고지는 위 폰트 항목을 참조합니다.
- **Unity MCP (CoplayDev)**: [CoplayDev/unity-mcp](https://github.com/CoplayDev/unity-mcp) 패키지를 Git URL로 참조하고 있으며 해당 버전의 라이선스가 적용됩니다.
- **오디오 처리 도구**: 이전 커밋의 `Artifacts/AudioTools/python/`에 Python 패키지(cffi, NumPy, pycparser, SoundFile, typing_extensions 등)와 미디어 처리 구성요소가 포함되어 있었습니다. 각 패키지의 기존 LICENSE 및 [SoundFile 공식 배포처](https://github.com/bastibe/python-soundfile)를 보존해야 합니다. 일부 미디어 라이브러리는 LGPL 등 별도 조건을 가지므로 배포 형태에 따른 고지·대응 소스 제공 등 의무가 충족되는지 추가 점검이 필요합니다.

## 4. 공개·재사용 시 주의 사항

- 저장소가 공개되어 있다는 사실만으로 독립적인 저작물의 재사용·상업적 이용·재배포 허가가 자동으로 부여되는 것은 아닙니다.
- 외부 리소스의 원본 고지, 워터마크, 라이선스 파일을 임의로 삭제하지 마세요.
- 효과음·음악·영상 등 개별 파일의 출처 및 생성 당시 조건, 폰트 SDF 변환 조건, 외부 바이너리 배포 조건 중 미확인 사항은 해당 권리자 또는 원본 약관을 통해 확인해야 합니다.
- 이 문서는 리소스 출처 안내이며 전체 저장소 및 과거 커밋에 대한 완전한 라이선스 감사 결과나 법률적 보증은 아닙니다.

## 5. 추가 준수 점검 (2026-12-23)

- ElevenLabs: README 제목에 출처를 표시했습니다. 개별 공개 콘텐츠 제목에도 동일한 표시가 필요하며, 무료 생성 음성은 상업적 이용이 불가합니다. 유료 구독 전 생성물에 상업적 권한이 소급되지 않습니다. [공식 한국어 안내](https://elevenlabs.io/docs/ko/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform). 실제 생성 당시 플랜 및 개별 파일은 미검증입니다.
- Kling AI: 생성 당시 요금제, 약관, 원본 영상의 워터마크 및 공개 원본 재배포 허용 여부를 확인하기 전에는 준수 완료로 간주하지 않습니다.
- DNFBitBitv2: TMP SDF 에셋의 공개 재배포에 대한 권리자 확인이 필요합니다. 확인이 불가능하면 수정·재배포가 허용되는 OFL 폰트로 교체하는 것을 권장합니다.
- 오디오 도구: 기존 license_notes.md에는 libFLAC, libogg, libopus, libvorbis의 BSD-3-Clause 및 libmp3lame, libmpg123의 LGPL 조건과 소스 링크가 있습니다. 이 고지만으로 정확한 바이너리에 대응하는 소스 및 배포 의무가 충족되었다고 단정할 수 없습니다. 개발 전용 의존성이라면 실행 의존성을 확인한 뒤 설치형 의존성으로 전환하고 바이너리의 Git 추적을 제외하는 것을 권장합니다.
- 기존 커밋 및 이미 복제된 사본은 문서 추가로 변경되지 않습니다. 원본 재배포 권한이 확인되지 않은 파일은 공개 범위를 제한하는 것이 안전합니다.

## 6. 개발 도구 정리

설치된 Python 패키지 디렉터리를 현재 브랜치에서 제거하고 Git 추적을 제외했습니다. 재설치는 [AudioTools 안내](Artifacts/AudioTools/README.md)를 참조하세요. 이전 커밋에는 바이너리가 남아 있으며 과거 배포 의무가 해소된 것은 아닙니다. Unity 실행 및 빌드는 아직 검증하지 않았습니다.

## 프로젝트 자체의 권리 고지

프로젝트 기여자가 권리를 보유한 코드 및 창작물에 대해서는 별도의 이용 허락을 부여하지 않습니다. 법령 또는 GitHub 이용약관에 따라 허용되는 행위를 제외하고, 권리자의 사전 허락 없는 재배포, 상업적 이용 및 자신의 창작물로 표시하는 행위는 허용되지 않습니다. 제3자 리소스에는 각 원래 라이선스가 우선하며, 이 고지는 해당 라이선스의 권리를 제한하지 않습니다.
