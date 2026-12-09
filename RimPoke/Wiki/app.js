(function () {
  "use strict";

  const D = window.PKC_WIKI_DATA;
  const G = window.PKC_GALLERY_DATA || { total: 0, categories: [], dirs: [], rows: [] };
  if (!D) {
    document.getElementById("mainContent").innerHTML =
      '<div class="panel"><h3>百科数据加载失败</h3><p>未找到 window.PKC_WIKI_DATA，请确认同目录存在 data/wiki_data.js。</p></div>';
    return;
  }

  // ==================== 基础索引构建 ====================
  const speciesByDef = new Map();
  const speciesByKey = new Map();
  D.species.forEach((s) => {
    speciesByDef.set(s.defName, s);
    speciesByKey.set(s.speciesKey, s);
  });

  // 常见别名 / 旧译名，保证搜索“裂空座”也能找到烈空坐
  const SPECIES_ALIASES = {
    rayquaza: ["裂空座", "裂空坐"]
  };
  const speciesAliasText = (s) => (SPECIES_ALIASES[s.speciesKey] || []).join(" ");

  // 形态统计：常规特殊形态 + Mega + 超极巨，用于图鉴徽章与筛选
  const megaBySpecies = new Map();
  (D.mechanics.gimmicks.mega || []).forEach((m) => {
    if (!megaBySpecies.has(m.key)) megaBySpecies.set(m.key, []);
    megaBySpecies.get(m.key).push(m);
  });
  const gmaxBySpecies = new Map();
  (D.mechanics.gimmicks.gmaxList || []).forEach((g) => gmaxBySpecies.set(g.key, g));
  const formCountBySpecies = new Map();
  D.species.forEach((s) => {
    const count = (s.specialForms || []).length
      + (megaBySpecies.get(s.speciesKey) || []).length
      + (gmaxBySpecies.has(s.speciesKey) ? 1 : 0);
    if (count > 0) formCountBySpecies.set(s.speciesKey, count);
  });

  const itemByDef = new Map();
  D.items.forEach((i) => itemByDef.set(i.defName, i));

  const buildingByDef = new Map();
  D.buildings.forEach((b) => buildingByDef.set(b.defName, b));

  const plantByDef = new Map();
  D.plants.forEach((p) => plantByDef.set(p.defName, p));

  const terrainByDef = new Map();
  D.terrains.forEach((t) => terrainByDef.set(t.defName, t));

  const researchByDef = new Map();
  D.research.forEach((r) => researchByDef.set(r.defName, r));

  const moveByShort = new Map();
  const moveByDef = new Map();
  D.moves.forEach((m) => {
    moveByShort.set(m.shortId, m);
    if (m.defName) moveByDef.set(m.defName, m);
  });

  const traitByLabel = new Map();
  D.traits.forEach((t) => traitByLabel.set(t.label, t));

  const hediffByDef = new Map();
  D.hediffs.forEach((h) => hediffByDef.set(h.defName, h));

  const recipeByDef = new Map();
  const recipesByProduct = new Map();
  const recipesByIngredient = new Map();
  D.recipes.forEach((r) => {
    recipeByDef.set(r.defName, r);
    r.products.forEach(([prodDef]) => {
      if (!recipesByProduct.has(prodDef)) recipesByProduct.set(prodDef, []);
      recipesByProduct.get(prodDef).push(r);
    });
    const seenIng = new Set();
    r.ingredients.forEach(([ingDef, , alts]) => {
      [ingDef, ...(alts || [])].forEach((id) => {
        if (!seenIng.has(id)) {
          seenIng.add(id);
          if (!recipesByIngredient.has(id)) recipesByIngredient.set(id, []);
          recipesByIngredient.get(id).push(r);
        }
      });
    });
  });


  // ==================== 关键词互链 ====================
  function escapeRegExp(str) {
    return String(str).replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
  }

  const LINK_TARGETS = new Map();
  const LINK_BLACKLIST = new Set([
    "攻击", "防御", "速度", "特攻", "特防", "生命", "一般", "火", "水", "电", "草", "冰", "格斗", "毒",
    "地面", "飞行", "超能力", "虫", "岩石", "幽灵", "龙", "恶", "钢", "妖精", "技能", "属性", "道具",
    "物品", "建筑", "研究", "配方", "状态", "特性", "性格", "伤害", "等级", "经验", "亲密度", "进化",
    "战斗", "工作", "食物", "休息", "医疗", "殖民者", "宝可梦", "玩家", "目标", "能力", "效果", "时间",
    "天气", "火焰", "水流", "电击", "冰冻", "剧毒", "睡眠", "麻痹", "灼伤", "召唤", "治疗", "回复"
  ]);

  function addLink(keyword, target) {
    if (!keyword || keyword.length < 2 || LINK_BLACKLIST.has(keyword) || LINK_TARGETS.has(keyword)) return;
    LINK_TARGETS.set(keyword, target);
  }

const SECTION_LINKS = {
    "技能系统": { tab: "systems", scroll: "skillsSection" },
    "属性与伤害": { tab: "systems", scroll: "statsSection" },
    "性格与特性": { tab: "systems", scroll: "natureSection" },
    "环世界联动": { tab: "systems", scroll: "integrationSection" },
    "携带物": { tab: "gear", scroll: "heldSection" },
    "基地设施": { tab: "gear", scroll: "facilitySection" },
    "远征派遣": { tab: "gear", scroll: "expeditionSection" },
    "养成工具": { tab: "gear", scroll: "toolsSection" },
    "阵地陷阱": { tab: "gear", scroll: "hazardSection" },
    "特殊形态": { tab: "gear", scroll: "formSection" },
    "爆发系统": { tab: "gear", scroll: "gimmickSection" },
    "稀有度": { tab: "gear", scroll: "raritySection" },
    "捕获公式": { tab: "obtain", scroll: "catchSection" },
    "培育屋": { tab: "obtain", scroll: "breedingSection" },
    "化石复活": { tab: "obtain", scroll: "fossilSection" },
    "树果诱饵": { tab: "obtain", scroll: "fossilSection" },
    "道馆联盟": { tab: "league", scroll: "leagueSection" },
    "特殊事件": { tab: "events", scroll: "eventsSection" },
    "Mega进化": { tab: "gear", scroll: "gimmickSection" },
    "极巨化": { tab: "gear", scroll: "gimmickSection" },
    "太晶化": { tab: "gear", scroll: "gimmickSection" },
    "Z招式": { tab: "gear", scroll: "gimmickSection" },
    "原始回归": { tab: "gear", scroll: "gimmickSection" },
    "牵绊变身": { tab: "gear", scroll: "gimmickSection" },
    "究极爆发": { tab: "gear", scroll: "gimmickSection" },
    "互斥规则": { tab: "config" },
    "硬核爆发限制": { tab: "config" },
    "闪光": { tab: "gear", scroll: "raritySection" },
    "霸主": { tab: "gear", scroll: "raritySection" },
    "宝可梦病毒": { tab: "gear", scroll: "raritySection" },
    "捕获": { tab: "obtain", scroll: "catchSection" },
    "投球": { tab: "obtain", scroll: "catchSection" }
  };
  Object.keys(SECTION_LINKS).forEach((k) => addLink(k, { kind: "tab", ...SECTION_LINKS[k] }));
  D.species.forEach((x) => addLink(x.label, { kind: "species", key: x.defName }));
  D.species.forEach((x) => (SPECIES_ALIASES[x.speciesKey] || []).forEach((alias) => addLink(alias, { kind: "species", key: x.defName })));
  D.traits.forEach((x) => addLink(x.label, { kind: "trait", key: x.label }));
  D.items.forEach((x) => addLink(x.label, { kind: "item", key: x.defName }));
  D.buildings.forEach((x) => addLink(x.label, { kind: "building", key: x.defName }));
  D.plants.forEach((x) => addLink(x.label, { kind: "plant", key: x.defName }));
  D.terrains.forEach((x) => addLink(x.label, { kind: "terrain", key: x.defName }));
  D.research.forEach((x) => addLink(x.label, { kind: "research", key: x.defName }));
  D.hediffs.forEach((x) => addLink(x.label, { kind: "hediff", key: x.defName }));
  D.incidents.forEach((x) => addLink(x.label, { kind: "tab", tab: "events", scroll: `event-${x.defName}` }));

  
  const LINK_KEYWORDS = Array.from(LINK_TARGETS.keys()).sort((a, b) => b.length - a.length);
  const LINK_RE = new RegExp(LINK_KEYWORDS.map(escapeRegExp).join("|"), "gi");

  function linkify(raw) {
    if (raw === null || raw === undefined || raw === "") return "";
    const text = String(raw);
    LINK_RE.lastIndex = 0;
    let out = "";
    let last = 0;
    let m;
    const seen = new Set();
    while ((m = LINK_RE.exec(text)) !== null) {
      const word = m[0];
      const target = LINK_TARGETS.get(word) || LINK_TARGETS.get(word.toLowerCase());
      if (!target) continue;
      if (m.index < last) continue;
      const id = target.kind + "|" + (target.key || target.tab || "") + "|" + (target.scroll || "");
      if (seen.has(id)) continue;
      seen.add(id);
      out += esc(text.slice(last, m.index));
      if (target.kind === "tab") {
        out += `<button type="button" class="kw-link" data-tab="${esc(target.tab)}"${target.scroll ? ` data-scroll-id="${esc(target.scroll)}"` : ""}>${esc(word)}</button>`;
      } else {
        out += `<button type="button" class="kw-link" data-open-kind="${esc(target.kind)}" data-open-key="${esc(target.key)}">${esc(word)}</button>`;
      }
      last = m.index + word.length;
    }
    out += esc(text.slice(last));
    return out;
  }

  function linkifyDomText(root) {
    if (!root) return;
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    const nodes = [];
    while (walker.nextNode()) nodes.push(walker.currentNode);
    for (const node of nodes) {
      const value = node.nodeValue;
      if (!value || !value.trim()) continue;
      const parent = node.parentElement;
      if (parent && parent.closest("button,a,summary,script,style,option,select,input,textarea")) continue;
      const html = linkify(value);
      if (html === esc(value)) continue;
      const span = document.createElement("span");
      span.innerHTML = html;
      node.parentNode.replaceChild(span, node);
    }
  }

  // 根据招式 shortId 反向计算哪些物种可学会该招式
  const moveLearnersMap = new Map();
  D.species.forEach((sp) => {
    const lvMap = new Map();
    sp.lvMoves.forEach(([lv, sh]) => {
      if (!lvMap.has(sh)) lvMap.set(sh, `Lv.${lv}`);
    });
    sp.tmMoves.forEach((sh) => {
      if (!lvMap.has(sh)) lvMap.set(sh, "TM");
    });
    lvMap.forEach((how, sh) => {
      if (!moveLearnersMap.has(sh)) moveLearnersMap.set(sh, []);
      moveLearnersMap.get(sh).push({ sp, how });
    });
  });

  // ==================== 工具函数 ====================
  function esc(str) {
    if (str === null || str === undefined) return "";
    return String(str)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function spriteUrl(texPath, dir) {
    return `../Textures/${texPath}_${dir || "south"}.png`;
  }

  function texPathFromSouthUrl(url) {
    if (!url) return "";
    const m = String(url).match(/^\.\.\/RimPoke\/Textures\/(.+)_south\.png$/i);
    return m ? m[1] : "";
  }

  function resolveSpeciesDetailTex(s) {
    return s ? s.tex : "";
  }

  function isExtAnimAction(action) {
    return action === "shoot" || action === "charge" || action === "hurt" || action === "hop";
  }

  function getAnimStageProps(action, dir) {
    const act = action || "walk";
    const d = dir || "south";
    const isWest = d === "west";
    if (act === "attack" || act === "charge") {
      const rowY = d === "north" ? "57.1429%" : ((d === "east" || isWest) ? "71.4286%" : "42.8571%");
      return { rowY, cls: `anim-stage anim-4f${isWest ? " anim-flip" : ""}` };
    }
    if (act === "idle" || act === "hurt") {
      if (d === "north") return { rowY: "100%", cls: "anim-stage anim-2f-a" };
      if (d === "east" || isWest) return { rowY: "85.7143%", cls: `anim-stage anim-2f-b${isWest ? " anim-flip" : ""}` };
      return { rowY: "85.7143%", cls: "anim-stage anim-2f-a" };
    }
    if (act === "sleep" || act === "hop") {
      return { rowY: "100%", cls: "anim-stage anim-2f-b" };
    }
    // walk / shoot
    const rowY = d === "north" ? "14.2857%" : ((d === "east" || isWest) ? "28.5714%" : "0%");
    return { rowY, cls: `anim-stage anim-4f${isWest ? " anim-flip" : ""}` };
  }

  function applyAnimStageState(stage) {
    if (!stage) return;
    let act = stage.dataset.action || "walk";
    const baseSheet = stage.dataset.baseSheet || "";
    const extSheet = stage.dataset.extSheet || "";
    const useExt = isExtAnimAction(act);
    if (useExt && !extSheet) {
      act = "walk";
      stage.dataset.action = act;
      const modal = stage.closest(".modal-card") || document;
      modal.querySelectorAll("[data-anim-action]").forEach((b) => {
        b.classList.toggle("active", b.dataset.animAction === "walk");
      });
    }
    const sheetUrl = (useExt && extSheet) ? extSheet : baseSheet;
    if (sheetUrl) {
      stage.style.backgroundImage = `url('${sheetUrl}')`;
    }
    const p = getAnimStageProps(act, stage.dataset.dir || "south");
    stage.className = p.cls;
    stage.style.setProperty("--anim-row-y", p.rowY);
  }

  function collectSpeciesSpriteVariants(s) {
    const rawTexUrl = s.tex ? spriteUrl(s.tex, "south") : "";
    const baseRes = s.res || 128;
    const shinyRes = s.shinyRes || baseRes;
    const candidates = [
      { key: "base", shortLabel: baseRes >= 256 ? `${baseRes}px 主图` : "128px 主图", label: `基础四向立绘 (${baseRes}×${baseRes})`, src: rawTexUrl, tex: s.tex || "", note: `${baseRes}px 四向` },
      { key: "shiny", shortLabel: "★ 闪光", label: `${s.shinyLabel || "闪光立绘"} (${shinyRes}×${shinyRes})`, src: s.shiny, tex: texPathFromSouthUrl(s.shiny), note: `★ ${shinyRes}px` },
      { key: "male", shortLabel: "♂ 雄性", label: "♂ 雄性变体 (HD)", src: s.male, tex: texPathFromSouthUrl(s.male), note: "♂ HD" },
      { key: "female", shortLabel: "♀ 雌性", label: "♀ 雌性变体 (HD)", src: s.female, tex: texPathFromSouthUrl(s.female), note: "♀ HD" },
      { key: "male_shiny", shortLabel: "★♂ 雄闪", label: "★♂ 雄性闪光", src: s.maleShiny, tex: texPathFromSouthUrl(s.maleShiny), note: "★♂" },
      { key: "female_shiny", shortLabel: "★♀ 雌闪", label: "★♀ 雌性闪光", src: s.femaleShiny, tex: texPathFromSouthUrl(s.femaleShiny), note: "★♀" },
      { key: "portrait", shortLabel: "头像", label: "256×256 图鉴头像", src: s.portrait, tex: "", note: "Portrait" },
      { key: "pack", shortLabel: "驮包", label: "商队负重驮包 (PokemonPack)", src: s.pack, tex: "", note: "Pack" },
      { key: "dessicated", shortLabel: "枯骨", label: "干枯骸骨态 (PokemonDessicated)", src: s.dessicated, tex: "", note: "Dessicated" }
    ];
    const seenSrc = new Set();
    return candidates.filter((it) => {
      if (!it.src || seenSrc.has(it.src)) return false;
      seenSrc.add(it.src);
      return true;
    });
  }

  function wornSpriteUrl(basePath, body, dir) {
    return `../Textures/${basePath}${body ? "_" + body : ""}_${dir || "south"}.png`;
  }

  function variantBadges(s) {
    if (!s) return "";
    const out = [];
    if ((s.res || 0) >= 256) out.push(`<span class="pill pill-green" style="font-size:10.5px;padding:1px 6px;" title="${s.res}×${s.res} 高清精灵">${s.res}</span>`);
    if (s.shiny) out.push(`<span class="pill pill-gold" style="font-size:10.5px;padding:1px 6px;" title="${esc(s.shinyLabel || "闪光精灵")}">★</span>`);
    if (s.male || s.female) {
      const sym = s.male && s.female ? "♂♀" : (s.male ? "♂" : "♀");
      out.push(`<span class="pill pill-blue" style="font-size:10.5px;padding:1px 6px;" title="性别变体">${sym}</span>`);
    }
    if (s.pack) out.push(`<span class="pill pill-neutral" style="font-size:10.5px;padding:1px 6px;" title="具备负重驮包贴图">驮包</span>`);
    return out.join("");
  }

  function renderSpriteVariants(s) {
    const items = collectSpeciesSpriteVariants(s);
    if (!items.length) return "";
    return `
      <div class="feature-card" style="background:#F7FBF8;border-color:#BFE6CB;">
        <div style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:8px;margin-bottom:8px;">
          <h4 style="margin:0;">🖼️ 全形态立绘 / 闪光 / 性别 / 驮包 / 枯骨（共 ${items.length} 组）</h4>
          <button type="button" class="btn btn-sm" data-gallery-jump="${esc(s.label)}">在全量图库查看「${esc(s.label)}」全部图片 ➜</button>
        </div>
        <div class="feature-grid">
          ${items.map((it) => `
            <div class="feature-card" style="background:#FFFFFF;text-align:center;">
              <div class="checker-bg" style="height:132px;display:flex;align-items:center;justify-content:center;border:1px solid var(--border-subtle);border-radius:6px;margin-bottom:6px;padding:4px;">
                ${imgWithFallback(it.src, it.label, "pixel-img variant-img", it.note)}
              </div>
              <strong style="font-size:12px;">${esc(it.label)}</strong>
              <div class="mono muted" style="font-size:11px;">${esc(it.note)}</div>
            </div>
          `).join("")}
        </div>
      </div>`;
  }

  function renderAnimSheetPanel(s) {
    const sheets = [
      { id: "base", label: "普色四态", src: s.animBase, extSrc: s.animExtBase || "" },
      { id: "base_shiny", label: "★ 闪光四态", src: s.animBaseShiny, extSrc: s.animExtBaseShiny || "" },
      { id: "male", label: "♂ 雄性四态", src: s.animMale, extSrc: s.animExtMale || "" },
      { id: "female", label: "♀ 雌性四态", src: s.animFemale, extSrc: s.animExtFemale || "" },
      { id: "male_shiny", label: "★♂ 雄闪四态", src: s.animMaleShiny, extSrc: s.animExtMaleShiny || "" },
      { id: "female_shiny", label: "★♀ 雌闪四态", src: s.animFemaleShiny, extSrc: s.animExtFemaleShiny || "" }
    ].filter((x) => !!x.src);
    if (!sheets.length) return "";
    const cur = sheets[0];
    const hasAnyExt = sheets.some((x) => !!x.extSrc);
    const extCount = sheets.filter((x) => !!x.extSrc).length;
    const initStage = getAnimStageProps("walk", "south");
    const panelTitle = hasAnyExt
      ? `🎞️ 512×1024 八态动作图集与实时序列帧预览（${sheets.length} 主 + ${extCount} 扩展）`
      : `🎞️ 512×1024 四态动作图集与实时序列帧预览（${sheets.length} 套）`;
    const panelSub = hasAnyExt
      ? "4列×8行 @ 128×128 (Walk/Attack/Idle/Sleep + Shoot/Charge/Hurt/Hop)"
      : "4列×8行 @ 128×128 (Walk / Attack / Idle / Sleep)";
    const thumbList = [];
    for (const sh of sheets) {
      thumbList.push({ label: sh.label, src: sh.src });
      if (sh.extSrc) thumbList.push({ label: sh.label + "·扩展", src: sh.extSrc });
    }
    return `
      <div class="feature-card" style="background:#FAF8FF;border-color:#D8CBFF;">
        <div style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:8px;margin-bottom:10px;">
          <h4 style="margin:0;">${panelTitle}</h4>
          <span class="mono muted" style="font-size:11px;">${panelSub}</span>
        </div>
        <div class="anim-preview-wrap">
          <div class="anim-stage-box checker-bg">
            <div id="spAnimStage" class="${initStage.cls}" data-action="walk" data-dir="south" data-base-sheet="${esc(cur.src)}" data-ext-sheet="${esc(cur.extSrc || "")}" style="background-image:url('${esc(cur.src)}');--anim-row-y:${initStage.rowY};"></div>
          </div>
          <div style="flex:1;min-width:220px;display:flex;flex-direction:column;gap:8px;">
            <div style="display:flex;flex-wrap:wrap;gap:4px;align-items:center;">
              <span class="muted" style="font-size:12px;">图集版本：</span>
              ${sheets.map((sh, idx) => `<button type="button" class="variant-tab ${idx === 0 ? "active" : ""}" data-anim-sheet="${esc(sh.src)}" data-anim-ext-sheet="${esc(sh.extSrc || "")}">${esc(sh.label)}</button>`).join("")}
            </div>
            <div style="display:flex;flex-wrap:wrap;gap:4px;align-items:center;">
              <span class="muted" style="font-size:12px;">动作状态：</span>
              <button type="button" class="dir-btn active" data-anim-action="walk">Walk 移动/振翅</button>
              <button type="button" class="dir-btn" data-anim-action="attack">Attack 近战</button>
              <button type="button" class="dir-btn" data-anim-action="idle">Idle 待机</button>
              <button type="button" class="dir-btn" data-anim-action="sleep">Sleep 睡眠</button>
              ${hasAnyExt ? `
              <button type="button" class="dir-btn" data-anim-action="shoot">Shoot 远程</button>
              <button type="button" class="dir-btn" data-anim-action="charge">Charge 蓄力</button>
              <button type="button" class="dir-btn" data-anim-action="hurt">Hurt 受击</button>
              <button type="button" class="dir-btn" data-anim-action="hop">Hop 欢呼</button>` : ""}
            </div>
            <div style="display:flex;flex-wrap:wrap;gap:4px;align-items:center;">
              <span class="muted" style="font-size:12px;">预览朝向：</span>
              <button type="button" class="dir-btn active" data-anim-dir="south">南(正)</button>
              <button type="button" class="dir-btn" data-anim-dir="east">东(右)</button>
              <button type="button" class="dir-btn" data-anim-dir="north">北(背)</button>
              <button type="button" class="dir-btn" data-anim-dir="west">西(镜像)</button>
            </div>
          </div>
          <div style="display:flex;flex-wrap:wrap;gap:8px;align-items:flex-end;">
            ${thumbList.map((th) => `
              <div style="text-align:center;">
                <div class="anim-sheet-thumb-box checker-bg" title="点击放大查看 512×1024 原始图集：${esc(th.label)}">
                  <img class="pixel-img" data-allow-zoom="1" src="${esc(th.src)}" alt="${esc(s.label)} ${esc(th.label)} 图集" loading="lazy" />
                </div>
                <div class="muted" style="font-size:11px;margin-top:3px;">${esc(th.label)}</div>
              </div>
            `).join("")}
          </div>
        </div>
      </div>`;
  }

  function imgWithFallback(src, alt, cls, fallbackText) {
    if (!src) {
      return `<span class="icon-fallback">${esc(fallbackText || "?")}</span>`;
    }
    return `<img src="${esc(src)}" alt="${esc(alt)}" class="${esc(cls || "")}" loading="lazy" onerror="this.style.display='none';if(this.nextElementSibling)this.nextElementSibling.style.display='inline-flex';" /><span class="icon-fallback" style="display:none">${esc(fallbackText || "?")}</span>`;
  }

  function typeColor(t) {
    return D.mechanics.typeColors[t] || "#64748B";
  }

  const TYPE_ICON_NAMES = {
    "一般": "Normal", "火": "Fire", "水": "Water", "草": "Grass", "电": "Electric",
    "冰": "Ice", "格斗": "Fighting", "毒": "Poison", "地面": "Ground", "飞行": "Flying",
    "超能力": "Psychic", "虫": "Bug", "岩石": "Rock", "幽灵": "Ghost", "龙": "Dragon",
    "恶": "Dark", "钢": "Steel", "妖精": "Fairy"
  };

  function typeBadge(t) {
    if (!t) return "";
    const iconName = TYPE_ICON_NAMES[t];
    const iconHtml = iconName
      ? `<img class="type-icon" src="../Textures/UI/Gizmos/Types/${iconName}_icon.png" alt="${esc(t)}" loading="lazy" />`
      : "";
    return `<span class="type-badge" style="background:${typeColor(t)}">${iconHtml}${esc(t)}</span>`;
  }

  // 特殊形态预览：优先展示 256×256 官方独立形态头像或高清形态精灵，无独立图时回退“基础贴图 + 形态染色”
  function renderFormThumb(speciesKey, form) {
    const sp = speciesByKey.get(speciesKey);
    const portraitUrl = form && form.portrait ? form.portrait : "";
    const texPath = (form && form.tex) || "";
    const fallbackTex = sp && sp.tex ? sp.tex : "";
    const hasDedicated = !!(portraitUrl || texPath);
    const url = portraitUrl || (texPath ? spriteUrl(texPath, "south") : (fallbackTex ? spriteUrl(fallbackTex, "south") : ""));
    if (!url) return "";
    const imgCls = portraitUrl ? "" : "pixel-img";
    const typeTint = form.type1 ? typeColor(form.type1) : "#94A3B8";
    const tint = form.tint || typeTint;
    const scale = Number(form.scaleMult || 1);
    const previewScale = hasDedicated ? 1 : Math.max(0.9, Math.min(1.45, 1 + (scale - 1) * 0.5));
    const category = form.category || "";
    const source = form.source || (/Mega/i.test(category) ? "mega" : /超极巨/.test(category) ? "gmax" : /觉醒/.test(category) ? "awaken" : "regular");
    const icon = source === "mega" ? "💎" : source === "gmax" ? "🌋" : source === "awaken" ? "✦" : "";
    return `<span class="form-thumb" style="--form-tint:${tint};--form-scale:${previewScale};--form-mask:url('${esc(url)}');background:radial-gradient(circle, ${tint}22 0%, transparent 72%);" title="${esc(form.label || (sp ? sp.label : ""))}">
      <img class="${imgCls}" src="${esc(url)}" alt="${esc(form.label || (sp ? sp.label : ""))}" loading="lazy" />
      ${hasDedicated ? "" : '<span class="form-tint-layer"></span>'}
      ${icon ? `<span class="form-system-icon">${icon}</span>` : ""}
    </span>`;
  }

  function resolveThingMeta(defName) {
    if (itemByDef.has(defName)) {
      const x = itemByDef.get(defName);
      return { kind: "item", key: defName, label: x.label, icon: x.icon, pixel: false };
    }
    if (buildingByDef.has(defName)) {
      const x = buildingByDef.get(defName);
      return { kind: "building", key: defName, label: x.label, icon: x.icon, pixel: false };
    }
    if (plantByDef.has(defName)) {
      const x = plantByDef.get(defName);
      return { kind: "plant", key: defName, label: x.label, icon: x.icon, pixel: false };
    }
    if (terrainByDef.has(defName)) {
      const x = terrainByDef.get(defName);
      return { kind: "terrain", key: defName, label: x.label, icon: x.icon, pixel: false };
    }
    if (speciesByDef.has(defName)) {
      const x = speciesByDef.get(defName);
      return { kind: "species", key: defName, label: x.label, icon: spriteUrl(x.tex, "south"), pixel: true };
    }
    const vName = D.vanillaNames[defName] || defName;
    return { kind: "", key: defName, label: vName, icon: "", pixel: false };
  }

  function renderSlotChip(defName, qty) {
    const m = resolveThingMeta(defName);
    const shortTag = (m.label || defName).slice(0, 2);
    const imgHtml = m.icon
      ? imgWithFallback(m.icon, m.label, m.pixel ? "pixel-img" : "", shortTag)
      : "";
    const qtyHtml = qty !== undefined && qty !== null ? `<span class="qty">×${qty}</span>` : "";
    if (m.kind) {
      return `<button type="button" class="slot-chip" data-open-kind="${esc(m.kind)}" data-open-key="${esc(m.key)}" title="${esc(m.label)} (${esc(defName)})">${imgHtml}<span>${esc(m.label)}</span>${qtyHtml}</button>`;
    }
    return `<span class="slot-chip" style="cursor:default;background:#FAFBFD;" title="RimWorld 原版物资 (${esc(defName)})"><span>${esc(m.label)}</span>${qtyHtml}</span>`;
  }

  function getEffectiveness(atkType, def1, def2) {
    if (!atkType) return 1;
    let mult = 1;
    const targets = [def1, def2].filter(Boolean);
    for (let i = 0; i < targets.length; i++) {
      const dt = targets[i];
      const imm = D.mechanics.immuneMap[atkType] || [];
      const str = D.mechanics.strongMap[atkType] || [];
      const res = D.mechanics.resistMap[atkType] || [];
      if (imm.includes(dt)) return 0;
      if (str.includes(dt)) mult *= 2;
      else if (res.includes(dt)) mult *= 0.5;
    }
    return mult;
  }

  function calcDefenseProfile(t1, t2) {
    const groups = { 4: [], 2: [], 0.5: [], 0.25: [], 0: [] };
    D.mechanics.types.forEach((atk) => {
      const m = getEffectiveness(atk, t1, t2);
      if (m !== 1 && groups[m]) groups[m].push(atk);
    });
    return groups;
  }

  function renderRecipeCard(r) {
    const ingHtml = r.ingredients.map(([d, c]) => renderSlotChip(d, c)).join("");
    const prodHtml = r.products.map(([d, c]) => renderSlotChip(d, c)).join("");
    const usersHtml = r.users.map((u) => {
      const b = buildingByDef.get(u);
      return b
        ? `<button type="button" class="link-btn" data-open-kind="building" data-open-key="${esc(u)}">${esc(b.label)}</button>`
        : `<span class="pill pill-neutral">${esc(u)}</span>`;
    }).join(" ");
    const resObj = r.research ? researchByDef.get(r.research) : null;
    const resHtml = resObj
      ? `<button type="button" class="link-btn" data-open-kind="research" data-open-key="${esc(resObj.defName)}">🔬 ${esc(resObj.label)}</button>`
      : `<span class="pill pill-green">初始解锁</span>`;

    return `<div class="recipe-card">
      <div class="recipe-head">
        <div>
          <strong style="font-size:13.5px;">${esc(r.label)}</strong>
          <span class="mono muted" style="margin-left:6px;">${esc(r.defName)}</span>
        </div>
        <span class="pill pill-neutral">工作量 ${r.work}</span>
      </div>
      <div class="recipe-flow">
        ${ingHtml}
        <div class="recipe-arrow"><span class="arr">➜</span><span>合成</span></div>
        ${prodHtml}
      </div>
      <div style="display:flex;flex-wrap:wrap;gap:6px;align-items:center;font-size:12px;">
        <span class="muted">工作台：</span>${usersHtml || "<span>通用工作台</span>"}
        <span class="muted" style="margin-left:auto;"></span>${resHtml}
      </div>
    </div>`;
  }

  // ==================== 状态管理 ====================
  const state = {
    tab: "intro",
    dex: { q: "", gen: "all", type: "all", work: "all", rarity: "all", sort: "id_asc", view: "grid", page: 1, pageSize: 48 },
    items: { sub: "item", cat: "all", q: "", view: "grid", page: 1, pageSize: 48 },
    moves: { sub: "move", type: "all", cat: "all", kind: "all", q: "", page: 1, pageSize: 48 },
    recipes: { sub: "recipes", user: "all", research: "all", q: "", page: 1, pageSize: 36, selectedTech: D.research[0]?.defName || "" },
    league: { region: D.league[0]?.regionId || "kanto", q: "" },
    obtain: { q: "" },
    gear: { q: "", cat: "all", formQ: "", formSource: "all" },
    events: { cat: "all" },
    guide: { atkType: "火", defType1: "草", defType2: "钢", hediffQ: "" },
    gallery: { cat: "all", dir: "all", vfxSet: "all", dirFilter: "all", q: "", size: "md", checker: true, page: 1, pageSize: 120 },
    modalStack: []
  };

  const TABS = [
    { id: "intro", label: "模组介绍", count: "v" + D.meta.modVersion },
    { id: "dex", label: "宝可梦图鉴", count: D.species.length },
    { id: "obtain", label: "获取与养成", count: D.mechanics.acquisition.methods.length + " 途径" },
    { id: "items", label: "物品与建筑", count: D.items.length + D.buildings.length + D.plants.length + D.terrains.length },
    { id: "moves", label: "招式与特性", count: D.moves.length + D.traits.length },
    { id: "systems", label: "技能·属性·特性", count: "4 大体系" },
    { id: "gear", label: "道具·设施", count: D.mechanics.gearGuide.heldItems.length + " 携带物" },
    { id: "recipes", label: "配方与科技", count: D.recipes.length + D.research.length },
    { id: "league", label: "道馆联盟", count: D.league.reduce((s, r) => s + r.stages.length, 0) },
    { id: "events", label: "特殊事件", count: D.incidents.length },
    { id: "guide", label: "机制与攻略", count: "全体系" },
    { id: "gallery", label: "全量图库", count: (G.total || 0).toLocaleString() + " 图" },
    { id: "config", label: "配置与参数", count: D.mechanics.settings.length }
  ];

  // ==================== 头部与侧边 Infobox 渲染 ====================
  function renderHeroAndTabs() {
    const hero = document.getElementById("heroBanner");
    hero.innerHTML = `
      <div class="hero-icon-box">
        ${imgWithFallback(D.meta.iconImg, D.meta.name, "", "PKC")}
      </div>
      <div>
        <div class="hero-eyebrow">
          <span class="pill pill-red">RimWorld ${esc(D.meta.supportedVersions.join(" / "))}</span>
          <span class="pill pill-blue">v${esc(D.meta.modVersion)} · 全量音画</span>
          <span class="pill pill-green">生态调查与全图鉴</span>
          <span class="pill pill-neutral">零前置 / 零 Harmony</span>
        </div>
        <h1 class="hero-title">
          RimPoke 边缘宝可梦 <span class="hero-title-en">RimPoke</span>
        </h1>
        <p class="hero-desc">
          仿照同人网页游戏同人网页宝可梦经营游戏制作的环世界 ${esc(D.meta.supportedVersions.join(" / "))} 完整全图鉴生态大型模组——收录全世代
          <strong>${D.species.length}</strong> 只宝可梦、<strong>${D.moves.length}</strong> 项原生 AbilityDef 招式、
          <strong>9</strong> 大地区 <strong>129</strong> 关道馆联盟、<strong>18</strong> 属性生存生态与历代四大爆发体系。
        </p>
      </div>
      <div class="hero-cover">
        ${imgWithFallback(D.meta.previewImg, "模组封面预览", "", "")}
      </div>
    `;

    const heroCard = hero.closest(".hero-card");
    if (heroCard) heroCard.classList.toggle("compact", state.tab !== "intro");

    const tabsEl = document.getElementById("wikiTabs");
    tabsEl.innerHTML = TABS.map((t) => `
      <button type="button" class="wiki-tab ${state.tab === t.id ? "active" : ""}" data-tab="${t.id}" title="${esc(t.label)} · ${esc(t.count)}">
        <span>${esc(t.label)}</span>
        <span class="tab-count">${esc(t.count)}</span>
      </button>
    `).join("");

    const activeTab = tabsEl.querySelector(".wiki-tab.active");
    if (activeTab && tabsEl.scrollWidth > tabsEl.clientWidth) {
      const ar = activeTab.getBoundingClientRect();
      const tr = tabsEl.getBoundingClientRect();
      tabsEl.scrollLeft = Math.max(0, tabsEl.scrollLeft + (ar.left - tr.left) - (tr.width - ar.width) / 2);
    }

    const curTab = TABS.find((t) => t.id === state.tab);
    document.getElementById("breadcrumbCurrent").textContent =
      `RimPoke 边缘宝可梦 (${curTab ? curTab.label : "介绍"})`;
  }

  function renderSideInfobox() {
    const side = document.getElementById("sideInfobox");
    const totalStages = D.league.reduce((s, r) => s + r.stages.length, 0);
    side.innerHTML = `
      <div class="infobox">
        <div class="infobox-head">
          <span>📋 模组基本资料 (Infobox)</span>
          <span class="mono muted">v${esc(D.meta.modVersion)}</span>
        </div>
        <table class="infobox-table">
          <tr><th>中文名</th><td><strong>${esc(D.meta.name)}</strong></td></tr>
          <tr><th>PackageId</th><td class="mono">${esc(D.meta.packageId)}</td></tr>
          <tr><th>支持版本</th><td>RimWorld <strong>${esc(D.meta.supportedVersions.join(", "))}</strong></td></tr>
          <tr><th>非商业声明</th><td>免费同人作品；贴图取自 PMDCollab / SpriteCollab (CC BY-NC 4.0) &amp; PokéAPI</td></tr>
        </table>
      </div>

      <div class="infobox">
        <div class="infobox-head"><span>📊 收录规模速览（点击跳转）</span></div>
        <div class="stat-grid-mini">
          <button type="button" class="mini-stat" data-tab="dex"><strong>${D.species.length}</strong><span>全世代宝可梦</span></button>
          <button type="button" class="mini-stat" data-tab="moves"><strong>${D.moves.length}</strong><span>原生招式</span></button>
          <button type="button" class="mini-stat" data-tab="items"><strong>${D.items.length + D.buildings.length}</strong><span>物品与建筑</span></button>
          <button type="button" class="mini-stat" data-tab="recipes"><strong>${D.recipes.length} / ${D.research.length}</strong><span>配方 / 科技树</span></button>
          <button type="button" class="mini-stat" data-tab="moves" data-sub="trait"><strong>${D.traits.length}</strong><span>正作经典特性</span></button>
          <button type="button" class="mini-stat" data-tab="league"><strong>${totalStages}</strong><span>道馆联盟关卡</span></button>
        </div>
      </div>

      <div class="infobox">
        <div class="infobox-head"><span>🧭 常用百科快捷入口</span></div>
        <ul class="toc-list">
          <li><button type="button" data-open-kind="species" data-open-key="PKC_Pikachu">⚡ 查看代表宝可梦：皮卡丘</button></li>
          <li><button type="button" data-open-kind="species" data-open-key="PKC_PorygonTwo">💠 查阅多边兽２型 (D-015已规范)</button></li>
          <li><button type="button" data-open-kind="building" data-open-key="PKC_HealingMachine">🏥 宝可梦中心回复机详情</button></li>
          <li><button type="button" data-open-kind="item" data-open-key="PKC_MasterBall">🟣 大师球获取配方与属性</button></li>
          <li><button type="button" data-tab="systems">⚙️ 技能·属性·性格特性·环世界联动</button></li><li><button type="button" data-tab="gear">🎒 携带物·设施·工具·特殊形态</button></li>
          <li><button type="button" data-tab="guide" data-calc-scroll="1">🧮 打开 18 属性克制计算器</button></li>
          <li><button type="button" data-tab="recipes" data-sub="tech">🔬 交互式 ${D.research.length} 项研究科技树</button></li>
          <li><a href="ECOLOGY.md">生态调查指南 / Ecology guide</a></li>
          <li><button type="button" data-tab="gallery">🖼️ 全量图库（${(G.total || 0).toLocaleString()} 张贴图 100% 收录）</button></li>
        </ul>
      </div>
    `;
  }

  // ==================== 主标签页渲染 ====================
  function renderTab() {
    renderHeroAndTabs();
    const mc = document.getElementById("mainContent");
    if (state.tab === "intro") mc.innerHTML = renderIntro();
    else if (state.tab === "dex") mc.innerHTML = renderDex();
    else if (state.tab === "obtain") mc.innerHTML = renderObtainTab();
    else if (state.tab === "events") mc.innerHTML = renderEventsTab();
    else if (state.tab === "systems") mc.innerHTML = renderSystemsTab();
    else if (state.tab === "gear") mc.innerHTML = renderGearTab();
    else if (state.tab === "items") mc.innerHTML = renderItemsTab();
    else if (state.tab === "moves") mc.innerHTML = renderMovesTab();
    else if (state.tab === "recipes") mc.innerHTML = renderRecipesTab();
    else if (state.tab === "league") mc.innerHTML = renderLeagueTab();
    else if (state.tab === "guide") mc.innerHTML = renderGuideTab();
    else if (state.tab === "gallery") mc.innerHTML = renderGalleryTab();
    else if (state.tab === "config") mc.innerHTML = renderConfigTab();
    if (state.tab !== "dex" && state.tab !== "gallery") linkifyDomText(mc);
  }

  // 1. 模组介绍
  function renderIntro() {
    const scHtml = D.scenarios.map((sc) => {
      const pokesHtml = sc.startPokemon.map(([d, c]) => renderSlotChip(d, c)).join("");
      const thingsHtml = sc.startThings.slice(0, 8).map(([d, c]) => renderSlotChip(d, c)).join("");
      return `<div class="feature-card" style="background:#FFF;">
        <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;margin-bottom:6px;">
          <h4 style="margin:0;">${esc(sc.label)}</h4>
          <span class="pill pill-blue">${sc.colonists} 名殖民者开局</span>
        </div>
        <p style="margin-bottom:8px;">${esc(sc.summary)}</p>
        <div style="font-size:12px;margin-bottom:6px;"><strong>初始宝可梦：</strong></div>
        <div style="display:flex;flex-wrap:wrap;gap:6px;margin-bottom:8px;">${pokesHtml}</div>
        <div style="font-size:12px;margin-bottom:6px;"><strong>核心起始物资：</strong></div>
        <div style="display:flex;flex-wrap:wrap;gap:6px;">${thingsHtml}${sc.startThings.length > 8 ? `<span class="pill pill-neutral">+${sc.startThings.length - 8} 项物资</span>` : ""}</div>
      </div>`;
    }).join("");

    const facHtml = D.factions.map((f) => `
      <div class="feature-card">
        <div style="display:flex;align-items:center;justify-content:space-between;gap:6px;margin-bottom:4px;">
          <h4 style="margin:0;">${esc(f.label)}</h4>
          <span class="pill ${f.hostile ? "pill-red" : "pill-green"}">${f.hostile ? "永久敌对反派" : "友好保护势力"}</span>
        </div>
        <p>${esc(f.desc)}</p>
      </div>
    `).join("");

    const incRows = D.incidents.map((i) => `
      <tr>
        <td><strong>${esc(i.label)}</strong></td>
        <td class="mono">${esc(i.defName)}</td>
        <td><span class="pill ${i.category === "ThreatBig" ? "pill-red" : "pill-blue"}">${i.category === "ThreatBig" ? "大型威胁" : "世界奇遇"}</span></td>
        <td>${i.baseChance}</td>
        <td>${i.minRefireDays} 天</td>
      </tr>
    `).join("");

    const songRows = D.songs.map((s) => `
      <tr>
        <td><strong>${esc(s.label)}</strong></td>
        <td class="mono">${esc(s.defName)}</td>
        <td><span class="pill ${s.tense ? "pill-red" : "pill-green"}">${s.tense ? "战斗/紧张" : "日常/城镇"}</span></td>
        <td>${esc(s.timeOfDay)}</td>
      </tr>
    `).join("");

    return `
      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">模组概述与核心体系</h2><span class="pill pill-red">RimWorld ${esc(D.meta.supportedVersions.join(" / "))} 原生 AbilityDef 架构</span></div>
        <p style="margin-top:0;">
          <strong>《RimPoke 边缘宝可梦》</strong> 是以同名网页同人作品为灵感构建的 RimWorld ${esc(D.meta.supportedVersions.join(" / "))} 大型全图鉴扩展模组。
          在边缘星球的未知群岛上，殖民者训练家们不再孤军奋战：你可以用精灵球与投球器收服全世代 <strong>${D.species.length}</strong> 种宝可梦，
          借助 <strong>13</strong> 项营地自动化工作调度与 <strong>18</strong> 属性专属生存生态建设家园，并挑战横跨 <strong>9</strong> 大地区的 <strong>129</strong> 座道馆联盟乃至无限对战塔。
        </p>
        <p class="muted" style="margin:8px 0 0;">🔗 正文中的高亮关键词可直接点击：宝可梦 / 物品 / 建筑 / 特性 / 状态会打开对应词条；技能、属性、携带物、设施、道馆、事件等系统关键词会跳转到对应分栏并定位到相关段落。</p>
        <div class="feature-grid">
          <div class="feature-card">
            <h4>⚔️ 原生 AbilityDef 技能树与完整传承</h4>
            <p>收录 <strong>${D.moves.length}</strong> 个原生招式、<strong>${D.traits.length}</strong> 项特性与 <strong>${D.species.length}</strong> 份官方习得表，支持射程环、AOE 预览与冷却扇形；全部特性与招式由实时运行时结算，进化后完整继承全部已习得技能与成长积淀。</p>
          </div>
          <div class="feature-card">
            <h4>🔎 生态调查与全图鉴获取（v7.0）</h4>
            <p>生态调查站、区域扫查与定向追踪生成报告；七类限时世界栖息地、基地生态调控器和传说信标提供普通种与特殊种的定向获取。12 种化石道具直接复活 15 种，另 10 种通过进化获得；化石种退出普通野生刷新与常规获取途径。</p>
          </div>
          <div class="feature-card">
            <h4>🌪️ 9 大元素连携 + 7 大流派光环</h4>
            <p>水电高压感电、火冰融冰爆汽、碎甲重击、食梦吸血等连携触发；晴天/雨天/沙暴/雪原/电气未来/圣光龙骑阵协同作战，配合 4 套 AI 战术与 35% 铁壁分伤。</p>
          </div>
          <div class="feature-card">
            <h4>🏡 13 项自动分工与 18 属性生存生态</h4>
            <p>火系无电室温供暖、冰系 -6°C 活体冷库、草系丰壤沃土化、电系耀斑生物静电急救、钢系探测地下矿脉、龙系 22 格真龙镇宅，外加 8 大双人营地共鸣。</p>
          </div>
          <div class="feature-card">
            <h4>✨ 历代四大爆发与温和生态交互</h4>
            <p>集成 ${D.mechanics.gimmicks.mega.length} 形态 Mega 进化、${D.mechanics.gimmicks.gmaxList.length} 只超极巨化与标准极巨场域、全 18 属性太晶化与 ${D.mechanics.gimmicks.exclusiveZ.length} 种专属 Z 招式；新增 25 种性格闲暇互动、不杀生温和采集、四季迁徙与飞空/瞬移后勤。</p>
          </div>
          <div class="feature-card">
            <h4>🎵 全量 1,025 叫声、24 专属 SFX 与 96 组 POT 特效</h4>
            <p>实装全部 ${D.species.length} 物种独立叫声、24 种系统事件音效与 849 招式全音效路由；支持<strong>按实际投出精灵球种显示捕捉动画与收放球配色</strong>、2.25 秒多阶段纯白剪影脉冲进化，全部 1,149 张 VfxFrames 特效帧均对齐 2 的幂次实现 1.7 零警告加载。</p>
          </div>
          <div class="feature-card">
            <h4>🖼️ 全闪光 / 形态头像 / 四方向建筑与服饰穿戴</h4>
            <p>全 <strong>1,025</strong> 物种与 <strong>248</strong> 个特殊形态均配独立闪光、高清精灵与 256×256 图鉴头像（支持图鉴内切换形态与闪光预览）；4 件训练家服饰具备 6 种体型真实穿戴贴图，全部 <strong>${D.buildings.length}</strong> 座建筑配四方向贴图（14 类带实时通电/治疗/孵蛋光效）。</p>
          </div>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">四套内置开局剧本（S-01 ～ S-04）</h2><span class="muted">全数实机校验 ConfigErrors = 0</span></div>
        <div class="feature-grid" style="grid-template-columns:repeat(auto-fill, minmax(360px, 1fr));">${scHtml}</div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">五大世界势力与 11 项事件清单</h2></div>
        <div class="feature-grid" style="margin-bottom:14px;">${facHtml}</div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>事件名称</th><th>DefName</th><th>分类</th><th>权重基数</th><th>最短冷却</th></tr></thead>
            <tbody>${incRows}</tbody>
          </table>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">商队贸易、原声 BGM 与开源素材署名</h2></div>
        <div style="display:flex;flex-wrap:wrap;gap:8px;margin-bottom:12px;">
          ${D.traders.map((tr) => `<span class="pill pill-blue">🛒 ${esc(tr.label)}（${tr.stockCount} 项独立货架）</span>`).join("")}
        </div>
        <div class="wiki-table-wrap" style="margin-bottom:14px;">
          <table class="wiki-table">
            <thead><tr><th>音轨说明</th><th>SongDef</th><th>场景类别</th><th>时段限制</th></tr></thead>
            <tbody>${songRows}</tbody>
          </table>
        </div>
        <div class="feature-card">
          <h4>🎨 非商业声明与社区画师致谢</h4>
          <p>宝可梦角色形象与版权归 Nintendo / Creatures / GAME FREAK / The Pokémon Company 所有，本 Mod 完全免费、无商业化收费。宝可梦四向像素图取自 <strong>PMDCollab / SpriteCollab (CC BY-NC 4.0)</strong> 社区 261 位画师作品；道具图标与基础数据参考 PokéAPI (BSD 3-Clause)。</p>
        </div>
      </section>
    `;
  }


  // ==================== 获取与养成 ====================
  function renderObtainTab() {
    const ac = D.mechanics.acquisition;
    const methodsHtml = ac.methods.map((m) => `
      <div class="feature-card" style="background:#FFF;">
        <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;margin-bottom:6px;">
          <h4 style="margin:0;">${m.icon} ${esc(m.name)}</h4>
          <span class="pill pill-blue">${esc(m.tag)}</span>
        </div>
        <p>${linkify(m.desc)}</p>
        <details style="margin-top:6px;">
          <summary style="cursor:pointer;font-size:12.5px;color:var(--brand-poke);">查看步骤与要点</summary>
          <div style="font-size:12.5px;margin-top:6px;">
            <strong>步骤：</strong><ol style="margin:4px 0 6px 18px;padding:0;">${m.steps.map((x) => `<li>${linkify(x)}</li>`).join("")}</ol>
            <strong>要点：</strong><ul style="margin:4px 0 0 18px;padding:0;">${m.tips.map((x) => `<li>${linkify(x)}</li>`).join("")}</ul>
          </div>
        </details>
      </div>`).join("");

    const factorsHtml = ac.catch.factors.map((f) => `
      <tr><td><strong>${esc(f.name)}</strong></td><td class="mono">${esc(f.value)}</td><td>${linkify(f.note)}</td></tr>`).join("");

    const ballsHtml = ac.catch.balls.map((b) => `
      <tr>
        <td><strong>${esc(b.name)}</strong><div class="mono muted">${esc(b.defName)}</div></td>
        <td class="mono">${esc(b.mult)}</td>
        <td>${esc(b.rule)}</td>
        <td>${linkify(b.bestFor)}</td>
      </tr>`).join("");

    const inheritHtml = ac.breeding.inherit.map((x) => `<li>${linkify(x)}</li>`).join("");

    const growthHtml = ac.growth.map((g) => `
      <div class="feature-card"><h4>${esc(g.name)}</h4><p>${linkify(g.desc)}</p></div>`).join("");

    const commissionHtml = ac.commissions.map((c) => `
      <div class="feature-card" style="background:#FFF;">
        <h4>${esc(c.kind)}</h4>
        <p>${linkify(c.desc)}</p>
        <p class="muted" style="margin-bottom:0;"><strong>奖励：</strong>${linkify(c.reward)}</p>
      </div>`).join("");

    return `
      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">宝可梦获取八路线（生态调查 / 捕获 / 培育 / 化石 / 诱饵 / 事件 / 委托 / 剧本）</h2><span class="pill pill-red">v7.0 全量补齐</span></div>
        <p style="margin-top:0;">${esc(ac.summary)}</p>
        <div class="feature-grid" style="grid-template-columns:repeat(auto-fill, minmax(330px, 1fr));">${methodsHtml}</div>
      </section>

      <section class="panel" id="catchSection">
        <div class="panel-header"><h2 class="panel-title">捕获公式、倍率与全部球种</h2></div>
        <div class="feature-card" style="background:#FFF8F6;border-color:#F6C8C9;">
          <h4>最终捕获率</h4>
          <div class="mono" style="font-size:13px;line-height:1.6;padding:8px 10px;background:#FFF;border-radius:8px;border:1px solid #F1D6D6;">${esc(ac.catch.formula)}</div>
          <p class="muted" style="margin:8px 0 0;">${ac.catch.status.map(linkify).join(" · ")}</p>
        </div>
        <div class="wiki-table-wrap" style="margin-top:12px;">
          <table class="wiki-table">
            <thead><tr><th>加成项</th><th>数值</th><th>说明</th></tr></thead>
            <tbody>${factorsHtml}</tbody>
          </table>
        </div>
        <h4 style="margin:16px 0 8px;">全部球种速查（${ac.catch.balls.length} 种）</h4>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>球种</th><th>基础倍率</th><th>特殊规则</th><th>适用场景</th></tr></thead>
            <tbody>${ballsHtml}</tbody>
          </table>
        </div>
      </section>

      <section class="panel" id="breedingSection">
        <div class="panel-header"><h2 class="panel-title">培育屋生蛋与遗传规则</h2></div>
        <div class="feature-grid" style="margin-bottom:12px;">
          <div class="feature-card"><h4>产蛋与孵化</h4><p>${esc(ac.breeding.cycle)}</p></div>
          <div class="feature-card"><h4>暖源加速</h4><p>${esc(ac.breeding.warm)}</p></div>
          <div class="feature-card"><h4>配对条件</h4><ul style="margin:4px 0 0 18px;padding:0;">${ac.breeding.compatible.map((x) => `<li>${linkify(x)}</li>`).join("")}</ul></div>
        </div>
        <div class="feature-card">
          <h4>六维遗传与词条继承</h4>
          <ul style="margin:6px 0 0 18px;padding:0;">${inheritHtml}</ul>
        </div>
      </section>

      <section class="panel" id="fossilSection">
        <div class="panel-header"><h2 class="panel-title">化石复活、树果诱饵与太晶巢穴</h2></div>
        <div class="feature-grid">
          <div class="feature-card"><h4>🦴 化石复活</h4><p><strong>${esc(ac.fossil.building)}</strong></p><p>${esc(ac.fossil.output)}</p><p class="muted">${esc(ac.fossil.shiny)}</p><p class="muted" style="margin-bottom:0;"><strong>来源：</strong>${ac.fossil.sources.map(esc).join(" · ")}</p></div>
          <div class="feature-card"><h4>🍃 树果诱饵</h4><p><strong>${esc(ac.lure.building)}</strong></p><p>${esc(ac.lure.auto)}</p><p>${esc(ac.lure.manual)}</p><p>${esc(ac.lure.legendary)}</p></div>
          <div class="feature-card"><h4>🔮 太晶极巨巢穴</h4><p>${esc(ac.lure.den)}</p><p class="muted" style="margin-bottom:0;">巢穴奖励：太晶珠、L/XL 经验糖、神奇糖果、星星碎片。</p></div>
        </div>
      </section>

      <section class="panel" id="growthSection">
        <div class="panel-header"><h2 class="panel-title">养成体系：IV / EV / 性格 / 特性 / 闪光 / 霸主 / 病毒</h2></div>
        <div class="feature-grid">${growthHtml}</div>
      </section>

      <section class="panel" id="commissionSection">
        <div class="panel-header"><h2 class="panel-title">联盟委托：营救、清剿与生态采样</h2></div>
        <div class="feature-grid">${commissionHtml}</div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">快速跳转</h2></div>
        <div class="feature-grid">
          <button class="feature-card" type="button" data-tab="dex" style="text-align:left;cursor:pointer;"><h4>📖 全图鉴</h4><p>查看 1025 只宝可梦的属性、种族值、进化链、习得表与栖息地。</p></button>
          <button class="feature-card" type="button" data-tab="league" style="text-align:left;cursor:pointer;"><h4>🏟️ 道馆联盟</h4><p>查看 9 地区 129 关、道馆三阶试炼与无限对战塔奖励。</p></button>
          <button class="feature-card" type="button" data-tab="events" style="text-align:left;cursor:pointer;"><h4>🎲 特殊事件</h4><p>查看 11 项事件、8 大邪恶组织与稀有宝可梦出现方式。</p></button>
        </div>
      </section>
    `;
  }

  // ==================== 特殊事件 ====================
  function renderEventsTab() {
    const list = D.incidents || [];
    const misc = list.filter((i) => i.category !== "ThreatBig");
    const threat = list.filter((i) => i.category === "ThreatBig");

    const card = (i) => `
      <div class="feature-card" id="event-${esc(i.defName)}" style="background:#FFF;">
        <div style="display:flex;align-items:flex-start;justify-content:space-between;gap:8px;margin-bottom:6px;">
          <div>
            <h4 style="margin:0;">${i.icon || "🎲"} ${esc(i.label)}</h4>
            <div class="mono muted" style="font-size:11.5px;">${esc(i.defName)}</div>
          </div>
          <span class="pill ${i.category === "ThreatBig" ? "pill-red" : "pill-blue"}">${esc(i.tag || (i.category === "ThreatBig" ? "大型威胁" : "世界奇遇"))}</span>
        </div>
        <div style="display:flex;gap:6px;flex-wrap:wrap;margin-bottom:8px;">
          <span class="pill pill-neutral">权重 ${i.baseChance}</span>
          <span class="pill pill-neutral">最短 ${i.minRefireDays} 天</span>
        </div>
        <p style="margin-bottom:6px;"><strong>触发：</strong>${linkify(i.trigger || "玩家主基地地图")}</p>
        <p style="margin-bottom:6px;"><strong>效果：</strong>${linkify(i.effect || "")}</p>
        <p style="margin-bottom:6px;"><strong>奖励：</strong>${linkify(i.reward || "")}</p>
        <p class="muted" style="margin-bottom:0;"><strong>提示：</strong>${linkify(i.tips || "")}</p>
      </div>`;

    return `
      <section class="panel" id="eventsSection">
        <div class="panel-header"><h2 class="panel-title">11 项特殊事件总览</h2><span class="pill pill-red">生态 / 传说 / 威胁 / 团战</span></div>
        <p style="margin-top:0;">这些事件会直接改变地图生态、送来稀有宝可梦、开启团战或发动邪恶组织袭击。权重越高越常见；<span class="mono">最短间隔</span> 为两次同类事件之间的最小天数。</p>
        <div class="feature-grid" style="grid-template-columns:repeat(auto-fill, minmax(360px, 1fr));">${list.map(card).join("")}</div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">生态奇遇与稀有来源（${misc.length} 项）</h2></div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>事件</th><th>权重</th><th>最短间隔</th><th>核心产出</th></tr></thead>
            <tbody>${misc.map((i) => `<tr><td><strong>${i.icon || "🎲"} ${esc(i.label)}</strong></td><td class="mono">${i.baseChance}</td><td class="mono">${i.minRefireDays} 天</td><td>${esc(i.reward || i.effect)}</td></tr>`).join("")}</tbody>
          </table>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">大型威胁（${threat.length} 项）</h2></div>
        ${threat.map(card).join("")}
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">8 大邪恶组织突袭队</h2></div>
        ${(D.mechanics.evilTeams || []).map((t, idx) => {
          const pmList = [t.ace, ...t.party];
          return `<div class="stage-card">
            <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap;">
              <div>
                <strong>#${idx + 1} ${esc(t.team)}</strong>
                <span class="pill pill-red" style="margin-left:6px;">邪恶组织</span>
                <span class="pill pill-neutral" style="margin-left:4px;">首领：${esc(t.leader)}</span>
                <span class="pill pill-neutral" style="margin-left:4px;">王牌 Lv.${t.ace.lv}</span>
              </div>
              <span class="mono muted">${esc(t.ace.defName)}</span>
            </div>
            <div class="stage-party">
              ${pmList.map((pm) => {
                const sp = speciesByDef.get(pm.defName);
                const imgHtml = sp ? imgWithFallback(spriteUrl(sp.tex, "south"), pm.label, "pixel-img", "") : "";
                return `<button type="button" class="party-mon" data-open-kind="species" data-open-key="${esc(pm.defName)}">
                  ${imgHtml}
                  <span>${esc(pm.label)}</span>
                  <span class="mono muted">Lv.${pm.lv}</span>
                </button>`;
              }).join("")}
            </div>
          </div>`;
        }).join("")}
        <p class="muted" style="margin:10px 0 0;">袭击点数≥700 时首领与 Lv.38 王牌亲自压阵；喽啰数量 2~6、宝可梦数量 2~7，随袭击点数缩放。</p>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">联盟委托（3 类，不走随机事件池）</h2></div>
        <div class="feature-grid">
          ${D.mechanics.acquisition.commissions.map((c) => `
            <div class="feature-card">
              <h4>📋 ${esc(c.kind)}</h4>
              <p>${linkify(c.desc)}</p>
              <p class="muted" style="margin-bottom:0;"><strong>奖励：</strong>${linkify(c.reward)}</p>
            </div>`).join("")}
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">快速跳转</h2></div>
        <div class="feature-grid">
          <button class="feature-card" type="button" data-tab="obtain" style="text-align:left;cursor:pointer;"><h4>🎯 获取与养成</h4><p>查看捕获公式、全部球种、培育、化石与诱饵。</p></button>
          <button class="feature-card" type="button" data-tab="league" style="text-align:left;cursor:pointer;"><h4>🏟️ 道馆联盟</h4><p>查看 129 关联赛、道馆试炼与对战塔。</p></button>
          <button class="feature-card" type="button" data-tab="dex" style="text-align:left;cursor:pointer;"><h4>📖 全图鉴</h4><p>按属性、世代、工作适性筛选 1025 只宝可梦。</p></button>
        </div>
      </section>
    `;
  }


  // ==================== 技能·属性·特性·联动 ====================
  function renderSystemsTab() {
    const sg = D.mechanics.systemGuide;
    const sk = sg.skills;
    const st = sg.stats;
    const nat = sg.natures;

    const li = (arr) => arr.map((x) => `<li>${linkify(x)}</li>`).join("");
    const statCards = st.six.map((x) => `<div class="feature-card"><h4>${esc(x.name)}</h4><p>${linkify(x.desc)}</p></div>`).join("");
    const factorRows = st.damageFactors.map((f) => `<tr><td><strong>${esc(f.name)}</strong></td><td class="mono">${esc(f.value)}</td><td>${linkify(f.note)}</td></tr>`).join("");
    const natureGroups = nat.groups.map((g) => `<div class="feature-card"><h4>${esc(g.name)}</h4><p class="mono muted">${esc(g.natures)}</p><p>${linkify(g.effect)}</p></div>`).join("");
    const natureRows = D.mechanics.natures.map((n) => `<tr><td><strong>${esc(n.name)}</strong></td><td class="mono">${esc(n.plus)}</td><td class="mono">${esc(n.minus)}</td><td><span class="pill pill-neutral">${esc(n.group)}</span></td></tr>`).join("");
    const traitRows = sg.rimTraits.map((t) => `<tr><td><strong>${esc(t.name)}</strong></td><td><span class="pill ${t.type === "正面" ? "pill-green" : (t.type === "负面" ? "pill-red" : "pill-blue")}">${esc(t.type)}</span></td><td>${esc(t.group)}</td><td>${linkify(t.desc)}</td></tr>`).join("");
    const integrationCards = sg.integration.map((x) => `
      <div class="feature-card" style="background:#FFF;">
        <h4>${x.icon} ${esc(x.title)}</h4>
        <p>${linkify(x.desc)}</p>
        <ul style="margin:6px 0 0 18px;padding:0;font-size:12.5px;">${li(x.points)}</ul>
      </div>`).join("");

    return `
      <section class="panel" id="skillsSection">
        <div class="panel-header"><h2 class="panel-title">技能系统：RimWorld 原生 AbilityDef + TM 淬炼</h2><span class="pill pill-red">${D.moves.length} 个招式 · ${D.traits.length} 条特性词条</span></div>
        <p style="margin-top:0;">${linkify(sk.summary)}</p>
        <div class="feature-grid" style="margin-bottom:12px;">
          <div class="feature-card"><h4>技能槽与继承</h4><p>${esc(sk.slots)}</p></div>
          <div class="feature-card"><h4>招式学习器 TM</h4><ul style="margin:4px 0 0 18px;padding:0;font-size:12.5px;">${li(sk.tm)}</ul></div>
        </div>
        <div class="feature-grid" style="margin-bottom:12px;">
          <div class="feature-card"><h4>等级领悟与进化继承</h4><ul style="margin:4px 0 0 18px;padding:0;font-size:12.5px;">${li(sk.learn)}</ul></div>
          <div class="feature-card"><h4>战斗中的技能机制</h4><ul style="margin:4px 0 0 18px;padding:0;font-size:12.5px;">${li(sk.combat)}</ul></div>
        </div>
        <div class="feature-grid" style="margin-bottom:12px;">
          <div class="feature-card"><h4>异常状态与战术标记</h4><ul style="margin:4px 0 0 18px;padding:0;font-size:12.5px;">${li(sk.status)}</ul></div>
          <div class="feature-card"><h4>冷却缩减与刷新</h4><ul style="margin:4px 0 0 18px;padding:0;font-size:12.5px;">${li(sk.cooldownItems)}</ul></div>
        </div>
        <div class="feature-card"><h4>4 套 AI 战术</h4><ul style="margin:4px 0 0 18px;padding:0;font-size:12.5px;">${li(sk.ai)}</ul></div>
        <div style="margin-top:12px;display:flex;gap:8px;flex-wrap:wrap;">
          <button class="btn btn-sm" type="button" data-tab="moves">查看全部 ${D.moves.length} 个招式</button>
          <button class="btn btn-sm" type="button" data-tab="moves">查看全部特性</button>
        </div>
      </section>

      <section class="panel" id="statsSection">
        <div class="panel-header"><h2 class="panel-title">属性与伤害：六维、IV/EV、STAB 与完整乘区</h2></div>
        <p style="margin-top:0;">${linkify(st.summary)}</p>
        <div class="feature-grid" style="margin-bottom:12px;">${statCards}</div>
        <div class="feature-card" style="background:#FFF8F6;border-color:#F6C8C9;margin-bottom:12px;">
          <h4>战斗属性公式</h4>
          <div class="mono" style="font-size:13px;padding:8px 10px;background:#FFF;border-radius:8px;border:1px solid #F1D6D6;">${esc(st.formula)}</div>
          <ul style="margin:8px 0 0 18px;padding:0;font-size:12.5px;">${li(st.ivEv)}</ul>
        </div>
        <div class="feature-card" style="margin-bottom:12px;">
          <h4>伤害公式（简化）</h4>
          <div class="mono" style="font-size:13px;line-height:1.6;padding:8px 10px;background:#FFF;border-radius:8px;border:1px solid #E5EAF0;">${esc(st.damageFormula)}</div>
        </div>
        <div class="wiki-table-wrap" style="margin-bottom:12px;">
          <table class="wiki-table">
            <thead><tr><th>伤害乘区</th><th>数值</th><th>说明</th></tr></thead>
            <tbody>${factorRows}</tbody>
          </table>
        </div>
        <div class="feature-grid">
          <div class="feature-card"><h4>本系加成 STAB</h4><p>${esc(st.stab)}</p></div>
          <div class="feature-card"><h4>暴击</h4><p>${esc(st.crit)}</p></div>
          <div class="feature-card"><h4>18 属性</h4><p>${st.types.map((t) => `<span class="pill pill-neutral">${esc(t)}</span>`).join(" ")}</p><p class="muted" style="margin-top:8px;">完整克制矩阵与交互计算器在「机制与攻略」分栏。</p><button class="btn btn-sm" type="button" data-tab="guide">打开属性克制计算器</button></div>
        </div>
      </section>

      <section class="panel" id="natureSection">
        <div class="panel-header"><h2 class="panel-title">性格与特性：25 性格 · 19 环世界词条 · 314 条特性词条</h2></div>
        <p style="margin-top:0;">${linkify(nat.intro)}</p>
        <div class="feature-grid" style="margin-bottom:12px;">${natureGroups}</div>
        <h4 style="margin:16px 0 8px;">25 种性格完整修正</h4>
        <div class="wiki-table-wrap" style="margin-bottom:14px;">
          <table class="wiki-table">
            <thead><tr><th>性格</th><th>正向修正</th><th>负向修正</th><th>日常行为分组</th></tr></thead>
            <tbody>${natureRows}</tbody>
          </table>
        </div>
        <h4 style="margin:16px 0 8px;">19 种环世界特色词条</h4>
        <div class="wiki-table-wrap" style="margin-bottom:14px;">
          <table class="wiki-table">
            <thead><tr><th>词条</th><th>性质</th><th>分类</th><th>效果</th></tr></thead>
            <tbody>${traitRows}</tbody>
          </table>
        </div>
        <div class="feature-card">
          <h4>宝可梦特性（Ability）</h4>
          <p>每个物种拥有 2 个普通特性 + 1 个隐藏特性；培育时 60% 概率继承核心亲本的特性槽。特性会改变免疫、天气、低血量爆发、STAB、能力倍率、连携与工作表现。</p>
          <p class="muted">当前资料库收录 ${D.traits.length} 条特性词条。完整列表可在「招式与特性」分栏切换“特性”子栏查看。</p>
          <button class="btn btn-sm" type="button" data-tab="moves">打开招式与特性</button>
        </div>
      </section>

      <section class="panel" id="integrationSection">
        <div class="panel-header"><h2 class="panel-title">与环世界的联动机制</h2><span class="pill pill-blue">工作 / 需求 / 装备 / 科研 / 商队 / 外交</span></div>
        <div class="feature-grid" style="grid-template-columns:repeat(auto-fill, minmax(360px, 1fr));">${integrationCards}</div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">快速跳转</h2></div>
        <div class="feature-grid">
          <button class="feature-card" type="button" data-tab="moves" style="text-align:left;cursor:pointer;"><h4>📚 招式与特性</h4><p>查看 849 个招式的威力、命中、冷却、AOE 与学习表；314 条特性词条。</p></button>
          <button class="feature-card" type="button" data-tab="guide" style="text-align:left;cursor:pointer;"><h4>🧮 属性克制</h4><p>18 属性交互计算器、元素连携、天气倍率与编队光环。</p></button>
          <button class="feature-card" type="button" data-tab="obtain" style="text-align:left;cursor:pointer;"><h4>🎯 获取与养成</h4><p>捕获、培育、化石、诱饵与 IV/EV/闪光/病毒养成。</p></button>
        </div>
      </section>
    `;
  }


  // ==================== 道具·设施·工具 ====================
  function renderGearTab() {
    const gg = D.mechanics.gearGuide;
    const f = state.gear;
    const cats = ["all", ...Array.from(new Set(gg.heldItems.map((x) => x.category)))];
    const q = f.q.trim().toLowerCase();
    const held = gg.heldItems.filter((x) => {
      if (f.cat !== "all" && x.category !== f.cat) return false;
      if (!q) return true;
      return `${x.name} ${x.defName} ${x.effect} ${x.category}`.toLowerCase().includes(q);
    });

    const heldRows = held.map((x) => `
      <tr>
        <td><div class="entry-icon" style="width:34px;height:34px;">${imgWithFallback(x.icon, x.name, "", x.name.slice(0, 1))}</div></td>
        <td><strong>${esc(x.name)}</strong><div class="mono muted">${esc(x.defName)}</div></td>
        <td><span class="pill pill-neutral">${esc(x.category)}</span></td>
        <td>${linkify(x.effect)}</td>
      </tr>`).join("");

    const facilityCards = gg.facilities.map((x) => `
      <div class="feature-card" style="background:#FFF;">
        <h4>${x.icon} ${esc(x.name)}</h4>
        <p>${linkify(x.desc)}</p>
        <ul style="margin:6px 0 0 18px;padding:0;font-size:12.5px;">${x.points.map((p) => `<li>${linkify(p)}</li>`).join("")}</ul>
      </div>`).join("");

    const ex = D.mechanics.expeditionGuide;
    const expeditionRows = ex.routes.map((x) => `
      <tr><td><strong>${esc(x.name)}</strong></td><td>${esc(x.types)}</td><td class="mono">${esc(x.time)}</td><td>${linkify(x.rewards)}</td></tr>`).join("");
    const ecoExpeditionCards = (ex.ecology || []).map((x) => `
      <div class="feature-card" style="background:#FFF;">
        <h4>${esc(x.name)}</h4>
        <p class="mono" style="margin:6px 0;font-size:12.5px;">${esc(x.cost)}</p>
        <p>${linkify(x.effect)}</p>
      </div>`).join("");

    const toolCards = gg.tools.map((x) => `
      <div class="feature-card" style="background:#FFF;">
        <h4>${x.icon} ${esc(x.name)}</h4>
        <p>${linkify(x.desc)}</p>
      </div>`).join("");

    const hazardCards = gg.hazards.map((x) => `
      <div class="feature-card" style="background:#FFF;">
        <h4>${x.icon} ${esc(x.name)}</h4>
        <p>${linkify(x.desc)}</p>
      </div>`).join("");

    const gimmicks = D.mechanics.gimmicks || {};
    const formSpeciesMeta = new Map(D.species.map((s) => [s.speciesKey, s]));
    const formSpeciesLabel = new Map(D.species.map((s) => [s.speciesKey, s.label]));
    const moveLabelByDef = new Map(D.moves.map((m) => [m.defName, m.label]));
    const weatherLabels = { Clear: "晴朗", Fog: "雾尘", SnowGentle: "小雪", Rain: "雨天" };

    const FORM_SOURCES = [
      { key: "all", label: "全部" },
      { key: "regular", label: "常规形态" },
      { key: "mega", label: "Mega爆发" },
      { key: "gmax", label: "超极巨爆发" },
      { key: "awaken", label: "觉醒爆发" }
    ];
    const formSourceLabels = Object.fromEntries(FORM_SOURCES.map((s) => [s.key, s.label]));

    // 常规特殊形态 + 原始/究极/牵绊等觉醒爆发形态
    const regularFormRows = (gg.specialForms || []).map((x) => {
      const isAwaken = /传说特殊觉醒|羁绊特殊觉醒/.test(x.category || "");
      return { ...x, source: isAwaken ? "awaken" : "regular" };
    });

    // Mega 爆发形态
    const megaFormRows = (gimmicks.mega || []).map((m) => ({
      speciesKey: m.key,
      formId: m.formId,
      label: m.label,
      category: "Mega 超级进化",
      source: "mega",
      types: m.types,
      type1: m.type1 || (m.types || "").split("/")[0] || "",
      type2: m.type2 || (m.types || "").split("/")[1] || "",
      tint: m.tint || "",
      tex: m.tex || "",
      shinyTex: m.shinyTex || "",
      portrait: m.portrait || "",
      animSheet: m.animSheet || "",
      animSheetShiny: m.animSheetShiny || "",
      ability: m.ability,
      phyMult: m.atkMult,
      spAMult: m.spAMult,
      defMult: m.defMult,
      scaleMult: 1,
      moves: [],
      dynamicMoveType: "",
      trigger: `使用「Mega进化」指令激活${m.weather ? `；激活时天气转为${weatherLabels[m.weather] || m.weather}` : ""}；持续 6.0～7.2 小时，冷却 10 小时`
    }));

    // 超极巨爆发形态
    const gmaxFormRows = (gimmicks.gmaxList || []).map((g) => {
      const sp = formSpeciesMeta.get(g.key);
      return {
        speciesKey: g.key,
        formId: `gmax_${g.key}`,
        label: `超极巨化·${sp ? sp.label : g.key}`,
        category: "超极巨化",
        source: "gmax",
        types: sp ? `${sp.t1}${sp.t2 ? "/" + sp.t2 : ""}` : "",
        type1: sp ? sp.t1 : "",
        type2: sp ? sp.t2 : "",
        tint: g.tint || "",
        tex: g.tex || "",
        shinyTex: g.shinyTex || "",
        portrait: g.portrait || "",
        ability: "沿用原特性",
        phyMult: 1,
        spAMult: 1,
        defMult: 1,
        scaleMult: 1.85,
        moves: [g.move],
        dynamicMoveType: g.type,
        trigger: "使用「极巨化」指令激活；持续约 0.9 小时，冷却 10.4 小时；造成伤害后触发极巨场域/超极巨专属效果"
      };
    });

    const allForms = [...regularFormRows, ...megaFormRows, ...gmaxFormRows];
    const formQ = (f.formQ || "").trim().toLowerCase();
    const formSource = f.formSource || "all";
    const formSourcePills = FORM_SOURCES.map((s) => {
      const count = s.key === "all" ? allForms.length : allForms.filter((x) => x.source === s.key).length;
      return `<button type="button" class="fpill ${formSource === s.key ? "active" : ""}" data-form-source="${s.key}">${s.label} ${count}</button>`;
    }).join("");

    const filteredForms = allForms.filter((x) => {
      if (formSource !== "all" && x.source !== formSource) return false;
      if (!formQ) return true;
      const moveNames = (x.moves || []).map((d) => moveLabelByDef.get(d) || d).join(" ");
      const hay = `${formSpeciesLabel.get(x.speciesKey) || x.speciesKey} ${x.label} ${x.category} ${formSourceLabels[x.source]} ${x.types} ${x.ability} ${x.trigger} ${x.dynamicMoveType} ${moveNames}`.toLowerCase();
      return hay.includes(formQ);
    });

    const formRows = filteredForms.map((x) => {
      const moves = (x.moves || []).map((d) => moveLabelByDef.get(d) || d.replace(/^PKC_(Ab|Move)_/, ""));
      const moveText = moves.length ? moves.join("、") : "—";
      const syncText = x.dynamicMoveType ? `招牌技属性：${x.dynamicMoveType}` : "";
      const scale = Number(x.scaleMult || 1);
      const sourcePill = x.source === "mega" ? "pill-red" : x.source === "gmax" ? "pill-blue" : x.source === "awaken" ? "pill-green" : "pill-neutral";
      return `<tr>
        <td class="form-preview-cell">${renderFormThumb(x.speciesKey, x)}</td>
        <td><strong>${esc(formSpeciesLabel.get(x.speciesKey) || x.speciesKey)}</strong></td>
        <td>${esc(x.label)}</td>
        <td><span class="pill ${sourcePill}">${esc(formSourceLabels[x.source])}</span><div class="muted" style="font-size:11px;margin-top:2px;">${esc(x.category || "特殊形态")}</div></td>
        <td>${typeBadge(x.type1)}${x.type2 ? typeBadge(x.type2) : ""}</td>
        <td class="mono" style="white-space:nowrap;">物攻×${x.phyMult} 特攻×${x.spAMult} 防御×${x.defMult}</td>
        <td class="mono">${scale !== 1 ? `×${scale}` : "—"}</td>
        <td>${esc(moveText)}${syncText ? `<div class="muted">${esc(syncText)}</div>` : ""}</td>
        <td>${linkify(x.trigger || "")}</td>
      </tr>`;
    }).join("");

    const gimmickRules = gg.gimmickRules || [];
    const speciesLabel = (key) => {
      const sp = D.species.find((s) => s.speciesKey === key);
      return sp ? sp.label : key;
    };

    const gimmickCards = gimmickRules.map((x) => `
      <div class="feature-card gimmick-card">
        <h4>${x.icon || "◆"} ${esc(x.name)}</h4>
        ${x.tagline ? `<p class="gimmick-tagline">${esc(x.tagline)}</p>` : ""}
        <p>${linkify(x.desc)}</p>
        <div class="gimmick-meta">
          <span><b>适用</b>${linkify(x.applicable)}</span>
          <span><b>持续</b>${esc(x.duration)}</span>
          <span><b>冷却</b>${esc(x.cooldown)}</span>
          <span><b>核心倍率</b>${linkify(x.power)}</span>
          <span><b>凭证</b>${linkify(x.item)}</span>
          <span><b>互斥</b>${esc(x.mutual)}</span>
        </div>
        <ul class="gimmick-list">${(x.effects || []).map((e) => `<li>${linkify(e)}</li>`).join("")}</ul>
        ${(x.limits && x.limits.length) ? `<div class="gimmick-limits"><strong>限制与代价</strong><ul>${x.limits.map((e) => `<li>${linkify(e)}</li>`).join("")}</ul></div>` : ""}
        ${x.tips ? `<p class="gimmick-tip"><strong>实战提示：</strong>${linkify(x.tips)}</p>` : ""}
      </div>`).join("");

    const gimmickOverviewRows = gimmickRules.map((x) => `
      <tr>
        <td><strong>${x.icon || ""} ${esc(x.name)}</strong></td>
        <td>${linkify(x.applicable)}</td>
        <td class="mono">${esc(x.duration)}</td>
        <td class="mono">${esc(x.cooldown)}</td>
        <td>${linkify(x.power)}</td>
        <td>${linkify(x.item)}</td>
      </tr>`).join("");

    const globalCards = (gg.gimmickGlobal || []).map((x) => `
      <div class="feature-card" style="background:#FFF;">
        <h4>${x.icon || "◆"} ${esc(x.name)}</h4>
        <p>${linkify(x.desc)}</p>
        <ul class="gimmick-list">${(x.points || []).map((p) => `<li>${linkify(p)}</li>`).join("")}</ul>
      </div>`).join("");

    const maxMoveRows = (gg.maxMoveTypes || []).map((x) => `
      <tr>
        <td>${typeBadge(x.type)}</td>
        <td>${linkify(x.effect)}</td>
        <td class="mono">${esc(x.scope)}</td>
      </tr>`).join("");

    const zExclusiveRows = (gimmicks.exclusiveZ || []).map((x) => `
      <tr>
        <td><strong>${esc(speciesLabel(x.key))}</strong></td>
        <td>${esc(x.name)}</td>
        <td>${typeBadge(x.type)}</td>
        <td>${esc(x.category === "Physical" ? "物理" : x.category === "Special" ? "特殊" : "变化")}</td>
        <td class="mono">${x.power || "—"}</td>
        <td>${linkify(x.desc)}</td>
      </tr>`).join("");

    const zTypeRows = (gg.typeZ || gimmicks.typeZ || []).map((x) => `
      <tr>
        <td>${typeBadge(x.type)}</td>
        <td>${esc(x.name)}</td>
        <td>${esc(x.category === "Physical" ? "物理" : x.category === "Special" ? "特殊" : "变化")}</td>
        <td class="mono">${x.power}</td>
        <td class="mono">${x.radius}</td>
        <td>${linkify(x.desc)}</td>
      </tr>`).join("");

    const gmaxRows = (gimmicks.gmaxList || []).map((x) => `
      <tr>
        <td>${esc(speciesLabel(x.key))}</td>
        <td><strong>${esc(x.move)}</strong></td>
        <td>${typeBadge(x.type)}</td>
      </tr>`).join("");

    const rarityRows = gg.rarity.map((x) => `
      <tr><td><strong>${esc(x.name)}</strong></td><td class="mono">${esc(x.formula)}</td><td>${linkify(x.note)}</td></tr>`).join("");

    return `
      <section class="panel" id="heldSection">
        <div class="panel-header"><h2 class="panel-title">携带物系统（${gg.heldItems.length} 件可装备道具）</h2><span class="pill pill-red">每只宝可梦 1 件</span></div>
        <p style="margin-top:0;">${linkify(gg.heldIntro)}</p>
        <div class="filter-pills">
          ${cats.map((c) => `<button type="button" class="fpill ${f.cat === c ? "active" : ""}" data-held-cat="${esc(c)}">${c === "all" ? "全部" : esc(c)}</button>`).join("")}
        </div>
        <div class="toolbar">
          <input id="heldItemSearchInput" type="search" value="${esc(f.q)}" placeholder="搜索携带物名称、DefName 或效果..." />
        </div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>图标</th><th>携带物</th><th>分类</th><th>效果</th></tr></thead>
            <tbody>${heldRows || '<tr><td colspan="4" class="muted">没有匹配的携带物。</td></tr>'}</tbody>
          </table>
        </div>
      </section>

      <section class="panel" id="facilitySection">
        <div class="panel-header"><h2 class="panel-title">基地设施与独特建筑</h2><span class="pill pill-blue">${gg.facilities.length} 类核心设施</span></div>
        <div class="feature-grid" style="grid-template-columns:repeat(auto-fill, minmax(360px, 1fr));">${facilityCards}</div>
      </section>

      <section class="panel" id="expeditionSection">
        <div class="panel-header"><h2 class="panel-title">远征派遣与生态远征（v7.0）</h2></div>
        <p style="margin-top:0;">${linkify(ex.intro)}</p>
        <div class="feature-card" style="background:#FFF8F6;border-color:#F6C8C9;margin-bottom:12px;">
          <h4>耗时与大成功公式</h4>
          <div class="mono" style="font-size:12.5px;line-height:1.6;">${esc(ex.formula)}</div>
        </div>
        <div class="panel-header" style="margin-top:18px;"><h3 class="panel-title" style="font-size:16px;">生态远征动作</h3><span class="pill pill-green">区域搜寻 / 定向追踪 / 派遣捕捉</span></div>
        <p style="margin-top:0;">${linkify(ex.ecologyIntro || "")}</p>
        <div class="feature-grid" style="grid-template-columns:repeat(auto-fill, minmax(300px, 1fr));margin-bottom:14px;">${ecoExpeditionCards}</div>
        <div class="panel-header" style="margin-top:18px;"><h3 class="panel-title" style="font-size:16px;">五条物资远征路线</h3></div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>路线</th><th>推荐属性</th><th>基础耗时</th><th>主要奖励</th></tr></thead>
            <tbody>${expeditionRows}</tbody>
          </table>
        </div>
      </section>

      <section class="panel" id="toolsSection">
        <div class="panel-header"><h2 class="panel-title">养成工具与消耗品</h2></div>
        <div class="feature-grid" style="grid-template-columns:repeat(auto-fill, minmax(300px, 1fr));">${toolCards}</div>
      </section>

      <section class="panel" id="hazardSection">
        <div class="panel-header"><h2 class="panel-title">阵地陷阱与反制</h2></div>
        <div class="feature-grid">${hazardCards}</div>
      </section>

      <section class="panel" id="formSection">
        <div class="panel-header">
          <h2 class="panel-title">特殊形态与觉醒爆发形态总表（${allForms.length} 条 / ${new Set(allForms.map((x) => x.speciesKey)).size} 物种）</h2>
          <span class="pill pill-blue">含 Mega / 超极巨 / 原始 / 究极 / 牵绊</span>
        </div>
        <p style="margin-top:0;">${linkify("本表同时收录常规特殊形态与历代爆发形态：洛托姆家电、地区/传说合体、18 属性石板、战斗动态变形，以及 Mega 超级进化、超极巨化、原始回归、究极爆发、牵绊变身。太晶化与 Z 招式不会产生独立形态条目，其规则见「爆发系统规则」。")}</p>
        <p class="muted" style="margin-top:0;">贴图说明：游戏内 248 个特殊形态均已实装独立高清四向精灵、独立闪光四向精灵与 256×256 官方高清图鉴头像，且支持在游戏图鉴内切换形态与闪光状态；极少数纯机制协同条目回退「基础贴图 + 形态染色 + 体型缩放」。💎 为 Mega、🌋 为超极巨、✦ 为觉醒形态。</p>
        <div class="filter-pills">${formSourcePills}</div>
        <div class="toolbar">
          <input id="formSearchInput" type="search" value="${esc(f.formQ)}" placeholder="搜索宝可梦、形态、分类、属性、招式或触发方式..." />
          <span class="muted">显示 ${filteredForms.length} / ${allForms.length} 项</span>
        </div>
        <div class="wiki-table-wrap form-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>预览</th><th>宝可梦</th><th>形态</th><th>体系 / 分类</th><th>属性</th><th>能力倍率</th><th>体型</th><th>专属招式 / 招牌技属性</th><th>触发方式</th></tr></thead>
            <tbody>${formRows || '<tr><td colspan="9" class="muted">没有匹配的特殊形态。</td></tr>'}</tbody>
          </table>
        </div>
      </section>

      <section class="panel" id="gimmickSection">
        <div class="panel-header">
          <h2 class="panel-title">爆发系统规则：Mega / 极巨 / Z / 太晶 / 原始 / 究极 / 牵绊</h2>
          <span class="pill pill-red">7 套体系</span>
        </div>
        <p style="margin-top:0;">${linkify("本页按源码公式拆解每套爆发的适用对象、持续时间、冷却、倍率、护盾/穿透与限制。所有倍率都会与性格、特性、天气、场地、元素连携和携带物继续乘算，不存在“开启即无敌”的独立加区。")}</p>
        <div class="wiki-table-wrap" style="margin-bottom:16px;">
          <table class="wiki-table">
            <thead><tr><th>体系</th><th>适用</th><th>持续</th><th>冷却</th><th>核心倍率</th><th>硬核凭证</th></tr></thead>
            <tbody>${gimmickOverviewRows}</tbody>
          </table>
        </div>
        <div class="feature-grid gimmick-grid">${gimmickCards}</div>

        <h3 class="subhead">通用规则与设置</h3>
        <div class="feature-grid">${globalCards}</div>

        <h3 class="subhead">18 属性极巨场域效果</h3>
        <p class="muted" style="margin-top:0;">极巨化每次造成伤害后触发；超极巨专属招式若属性匹配，会用专属效果替换本表对应效果。</p>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>属性</th><th>命中后效果</th><th>作用范围</th></tr></thead>
            <tbody>${maxMoveRows}</tbody>
          </table>
        </div>

        <details class="fold-box">
          <summary>展开：20 种专属 Z 招式表</summary>
          <div class="wiki-table-wrap">
            <table class="wiki-table">
              <thead><tr><th>持有宝可梦</th><th>Z 招式</th><th>属性</th><th>类别</th><th>基础威力</th><th>附加效果</th></tr></thead>
              <tbody>${zExclusiveRows}</tbody>
            </table>
          </div>
        </details>

        <details class="fold-box">
          <summary>展开：18 属性通用 Z 招式表</summary>
          <div class="wiki-table-wrap">
            <table class="wiki-table">
              <thead><tr><th>属性</th><th>Z 招式</th><th>类别</th><th>基础威力</th><th>半径</th><th>附加效果</th></tr></thead>
              <tbody>${zTypeRows}</tbody>
            </table>
          </div>
        </details>

        <details class="fold-box">
          <summary>展开：30 种超极巨化专属招式表</summary>
          <div class="wiki-table-wrap">
            <table class="wiki-table">
              <thead><tr><th>宝可梦</th><th>超极巨招式</th><th>属性</th></tr></thead>
              <tbody>${gmaxRows}</tbody>
            </table>
          </div>
        </details>

        <p class="muted" style="margin:14px 0 0;">数值来源：<span class="mono">CompPokemon.cs</span>（激活/冷却/倍率）、<span class="mono">PokemonGimmickHelper.cs</span>（形态/Z/场域）、<span class="mono">Projectile_PokemonMove.cs</span>（伤害公式）、<span class="mono">Hediffs_Pokemon.xml</span>（持续/护甲/移速）。</p>
      </section>

      <section class="panel" id="raritySection">
        <div class="panel-header"><h2 class="panel-title">稀有度与成长曲线（源码公式）</h2></div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>系统</th><th>公式 / 规则</th><th>说明</th></tr></thead>
            <tbody>${rarityRows}</tbody>
          </table>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">快速跳转</h2></div>
        <div class="feature-grid">
          <button class="feature-card" type="button" data-tab="items" style="text-align:left;cursor:pointer;"><h4>📦 全部物品与建筑</h4><p>查看 ${D.items.length + D.buildings.length + D.plants.length + D.terrains.length} 件物品、建筑（含四方向/动态光效预览）、植物与地形的完整词条。</p></button>
          <button class="feature-card" type="button" data-tab="systems" style="text-align:left;cursor:pointer;"><h4>⚙️ 技能·属性·特性</h4><p>查看技能、六维、伤害乘区、性格与环世界联动。</p></button>
          <button class="feature-card" type="button" data-tab="obtain" style="text-align:left;cursor:pointer;"><h4>🎯 获取与养成</h4><p>捕获、培育、化石、诱饵与 IV/EV/闪光/病毒。</p></button>
        </div>
      </section>
    `;
  }

  // 2. 宝可梦图鉴
  function getFilteredSpecies() {
    const f = state.dex;
    const q = f.q.trim().toLowerCase();
    const list = D.species.filter((s) => {
      if (f.gen !== "all" && String(s.gen) !== f.gen) return false;
      if (f.type !== "all" && s.t1 !== f.type && s.t2 !== f.type) return false;
      if (f.work !== "all" && !s.work.includes(f.work)) return false;
      if (f.rarity === "legendary" && !s.isLeg) return false;
      if (f.rarity === "rare" && !s.isRare) return false;
      if (f.rarity === "mega" && !D.mechanics.gimmicks.mega.some((m) => m.key === s.speciesKey)) return false;
      if (f.rarity === "specialForm" && !formCountBySpecies.has(s.speciesKey)) return false;
      if (q) {
        const sfHay = (s.specialForms || []).map((sf) => `${sf.label} ${sf.category} ${sf.types} ${sf.ability} ${sf.trigger}`).join(" ");
        const megaHay = (megaBySpecies.get(s.speciesKey) || []).map((m) => `${m.label} Mega ${m.types} ${m.ability}`).join(" ");
        const gmaxHay = gmaxBySpecies.has(s.speciesKey) ? `超极巨化 ${gmaxBySpecies.get(s.speciesKey).move}` : "";
        const hay = `${s.id} #${s.id} ${s.label} ${s.defName} ${s.speciesKey} ${speciesAliasText(s)} ${s.t1} ${s.t2} ${s.work} ${s.abilities.join(" ")} ${sfHay} ${megaHay} ${gmaxHay}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });

    list.sort((a, b) => {
      if (f.sort === "bst_desc") return b.bst - a.bst || a.id - b.id;
      if (f.sort === "hp_desc") return b.stats[0] - a.stats[0] || a.id - b.id;
      if (f.sort === "atk_desc") return b.stats[1] - a.stats[1] || a.id - b.id;
      if (f.sort === "spa_desc") return b.stats[3] - a.stats[3] || a.id - b.id;
      if (f.sort === "spe_desc") return b.stats[5] - a.stats[5] || a.id - b.id;
      return a.id - b.id;
    });
    return list;
  }

  function renderDex() {
    const f = state.dex;
    const list = getFilteredSpecies();
    const totalPages = Math.max(1, Math.ceil(list.length / f.pageSize));
    if (f.page > totalPages) f.page = totalPages;
    const start = (f.page - 1) * f.pageSize;
    const pageItems = list.slice(start, start + f.pageSize);

    const workOptions = ["全部", "研究", "蓄电", "灭火", "耕作", "采矿", "伐木", "医疗", "搬运", "助工", "制造"];
    const genBtns = ["all", "1", "2", "3", "4", "5", "6", "7", "8", "9"].map((g) => `
      <button type="button" class="fpill ${f.gen === g ? "active" : ""}" data-dex-gen="${g}">
        ${g === "all" ? "全世代" : `第${g}代`}
      </button>
    `).join("");

    let contentHtml = "";
    if (pageItems.length === 0) {
      contentHtml = `<div class="feature-card"><p>未匹配到符合条件的宝可梦，请放宽属性或关键词过滤条件。</p></div>`;
    } else if (f.view === "grid") {
      contentHtml = `<div class="card-grid">${pageItems.map((s) => `
        <button type="button" class="dex-card" data-open-kind="species" data-open-key="${esc(s.defName)}">
          <div class="dex-card-top">
            <span>#${String(s.id).padStart(4, "0")}</span>
            <span>${s.isLeg ? "⭐传说" : (s.isRare ? "✦异兽/悖谬" : `BST ${s.bst}`)}</span>
          </div>
          <div class="dex-sprite-wrap">
            ${imgWithFallback(s.portrait || spriteUrl(s.tex, "south"), s.label, s.portrait ? "" : "pixel-img", s.label.slice(0, 2))}
          </div>
          <div class="dex-name">${esc(s.label)}</div>
          <div class="dex-types">${typeBadge(s.t1)}${s.t2 ? typeBadge(s.t2) : ""}${variantBadges(s)}${formCountBySpecies.has(s.speciesKey) ? `<span class="pill pill-blue" style="font-size:10.5px;padding:1px 6px;">✦${formCountBySpecies.get(s.speciesKey)}形态</span>` : ""}</div>
          <div class="dex-foot">
            <span>${esc(s.work || "全能")}</span>
            <span class="mono">HP ${s.stats[0]}</span>
          </div>
        </button>
      `).join("")}</div>`;
    } else {
      contentHtml = `<div class="wiki-table-wrap"><table class="wiki-table">
        <thead><tr><th>图鉴</th><th>形象</th><th>中文名 / DefName</th><th>属性</th><th>专精</th><th>BST</th><th>HP/物攻/物防/特攻/特防/速</th><th>特性</th></tr></thead>
        <tbody>${pageItems.map((s) => `
          <tr class="clickable" data-open-kind="species" data-open-key="${esc(s.defName)}">
            <td class="mono">#${String(s.id).padStart(4, "0")}</td>
            <td>${imgWithFallback(spriteUrl(s.tex, "south"), s.label, "pixel-img", "")}</td>
            <td><strong>${esc(s.label)}</strong> ${variantBadges(s)}${formCountBySpecies.has(s.speciesKey) ? ` <span class="pill pill-blue" style="font-size:10.5px;padding:1px 6px;">✦${formCountBySpecies.get(s.speciesKey)}特殊/爆发形态</span>` : ""}<div class="mono muted">${esc(s.defName)}</div></td>
            <td>${typeBadge(s.t1)} ${s.t2 ? typeBadge(s.t2) : ""}</td>
            <td>${esc(s.work)}</td>
            <td class="mono"><strong>${s.bst}</strong></td>
            <td class="mono">${s.stats.join(" / ")}</td>
            <td>${esc(s.abilities.join(" · "))}</td>
          </tr>
        `).join("")}</tbody>
      </table></div>`;
    }

    return `<section class="panel">
      <div class="panel-header">
        <h2 class="panel-title">全世代宝可梦图鉴（共 ${list.length} / ${D.species.length} 项）</h2>
        <div style="display:flex;gap:6px;">
          <button type="button" class="btn btn-sm ${f.view === "grid" ? "btn-primary" : ""}" data-dex-view="grid">网格图鉴</button>
          <button type="button" class="btn btn-sm ${f.view === "table" ? "btn-primary" : ""}" data-dex-view="table">数值简表</button>
        </div>
      </div>

      <div class="toolbar">
        <input id="dexSearchInput" type="search" value="${esc(f.q)}" placeholder="搜索宝可梦名称、#图鉴号、DefName 或特性..." />
        <select id="dexTypeSelect">
          <option value="all">全部 18 属性</option>
          ${D.mechanics.types.map((t) => `<option value="${t}" ${f.type === t ? "selected" : ""}>${t}属性</option>`).join("")}
        </select>
        <select id="dexWorkSelect">
          ${workOptions.map((w) => `<option value="${w === "全部" ? "all" : w}" ${f.work === (w === "全部" ? "all" : w) ? "selected" : ""}>专精：${w}</option>`).join("")}
        </select>
        <select id="dexRaritySelect">
          <option value="all" ${f.rarity === "all" ? "selected" : ""}>全部稀有度</option>
          <option value="legendary" ${f.rarity === "legendary" ? "selected" : ""}>仅限传说/幻兽</option>
          <option value="rare" ${f.rarity === "rare" ? "selected" : ""}>仅限异兽/悖谬</option>
          <option value="mega" ${f.rarity === "mega" ? "selected" : ""}>可 Mega 进化</option>
          <option value="specialForm" ${f.rarity === "specialForm" ? "selected" : ""}>拥有特殊形态 / Mega / 合体 / 动态变形</option>
        </select>
        <select id="dexSortSelect">
          <option value="id_asc" ${f.sort === "id_asc" ? "selected" : ""}>按图鉴号升序</option>
          <option value="bst_desc" ${f.sort === "bst_desc" ? "selected" : ""}>按种族值总和降序</option>
          <option value="hp_desc" ${f.sort === "hp_desc" ? "selected" : ""}>按 HP 降序</option>
          <option value="atk_desc" ${f.sort === "atk_desc" ? "selected" : ""}>按物攻降序</option>
          <option value="spa_desc" ${f.sort === "spa_desc" ? "selected" : ""}>按特攻降序</option>
          <option value="spe_desc" ${f.sort === "spe_desc" ? "selected" : ""}>按速度降序</option>
        </select>
      </div>

      <div class="filter-pills">${genBtns}</div>
      ${contentHtml}

      <div class="pager">
        <span>第 <strong>${f.page}</strong> / ${totalPages} 页（显示 ${start + 1}～${Math.min(start + f.pageSize, list.length)} 项）</span>
        <div class="pager-btns">
          <button type="button" class="btn btn-sm" data-dex-page="${Math.max(1, f.page - 1)}" ${f.page <= 1 ? "disabled" : ""}>上一页</button>
          <button type="button" class="btn btn-sm" data-dex-page="${Math.min(totalPages, f.page + 1)}" ${f.page >= totalPages ? "disabled" : ""}>下一页</button>
        </div>
      </div>
    </section>`;
  }

  // 3. 物品与建筑
  function renderItemsTab() {
    const f = state.items;
    const q = f.q.trim().toLowerCase();
    const subTabs = [
      { id: "item", label: `物品与道具 (${D.items.length})` },
      { id: "building", label: `营地建筑 (${D.buildings.length})` },
      { id: "plant", label: `树果植物 (${D.plants.length})` },
      { id: "terrain", label: `地面铺砖 (${D.terrains.length})` }
    ];

    let pool = [];
    let cats = [];
    if (f.sub === "item") {
      pool = D.items;
      cats = ["all", ...new Set(D.items.map((x) => x.subCat))];
    } else if (f.sub === "building") {
      pool = D.buildings;
      cats = ["all", ...new Set(D.buildings.map((x) => x.subCat))];
    } else if (f.sub === "plant") {
      pool = D.plants;
    } else {
      pool = D.terrains;
    }

    const filtered = pool.filter((x) => {
      if (cats.length > 0 && f.cat !== "all" && x.subCat !== f.cat) return false;
      if (q) {
        const hay = `${x.label} ${x.defName} ${x.desc} ${x.subCat || ""}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / f.pageSize));
    if (f.page > totalPages) f.page = totalPages;
    const start = (f.page - 1) * f.pageSize;
    const pageList = filtered.slice(start, start + f.pageSize);

    const catPills = cats.length > 0
      ? `<div class="filter-pills">${cats.map((c) => `
          <button type="button" class="fpill ${f.cat === c ? "active" : ""}" data-items-cat="${esc(c)}">${c === "all" ? "全部分类" : esc(c)}</button>
        `).join("")}</div>`
      : "";

    let bodyHtml = "";
    if (f.view === "grid") {
      bodyHtml = `<div class="card-grid" style="grid-template-columns:repeat(auto-fill, minmax(225px, 1fr));">${pageList.map((x) => {
        const metaTxt = f.sub === "item"
          ? `价值 ${x.value || "-"}`
          : (f.sub === "building" ? `尺寸 ${x.size} · HP ${x.hp}` : (f.sub === "plant" ? `生长 ${x.growDays}天 · 产量 ${x.harvestYield} · 256px 高清` : `美观 ${x.beauty}`));
        return `<button type="button" class="entry-card" data-open-kind="${f.sub}" data-open-key="${esc(x.defName)}">
          <div class="entry-card-row">
            <div class="entry-icon">${imgWithFallback(x.icon, x.label, "", x.label.slice(0, 2))}</div>
            <div style="min-width:0;flex:1;">
              <div class="dex-name">${esc(x.label)}</div>
              <div class="mono muted" style="font-size:11px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">${esc(x.defName)}</div>
              <div style="font-size:11px;color:var(--ink-muted);margin-top:2px;">${esc(metaTxt)}</div>
            </div>
          </div>
          <div style="font-size:12px;color:var(--ink-secondary);display:-webkit-box;-webkit-line-clamp:2;-webkit-box-orient:vertical;overflow:hidden;">${esc(x.desc)}</div>
        </button>`;
      }).join("")}</div>`;
    } else {
      bodyHtml = `<div class="wiki-table-wrap"><table class="wiki-table">
        <thead><tr><th>图标</th><th>中文名</th><th>DefName</th><th>分类/属性</th><th>关键数值</th><th>简介</th></tr></thead>
        <tbody>${pageList.map((x) => {
          const valStr = f.sub === "item" ? `价值 ${x.value}` : (f.sub === "building" ? `${x.size} / HP ${x.hp}` : (f.sub === "plant" ? `${x.growDays}天×${x.harvestYield}` : `美观 ${x.beauty}`));
          return `<tr class="clickable" data-open-kind="${f.sub}" data-open-key="${esc(x.defName)}">
            <td><div class="entry-icon" style="width:34px;height:34px;">${imgWithFallback(x.icon, x.label, "", x.label.slice(0, 1))}</div></td>
            <td><strong>${esc(x.label)}</strong></td>
            <td class="mono">${esc(x.defName)}</td>
            <td>${esc(x.subCat || f.sub)}</td>
            <td class="mono">${esc(valStr)}</td>
            <td style="max-width:340px;">${esc(x.desc)}</td>
          </tr>`;
        }).join("")}</tbody>
      </table></div>`;
    }

    return `<section class="panel">
      <div class="panel-header">
        <h2 class="panel-title">物品、建筑、植物与地形图鉴（共 ${filtered.length} 项）</h2>
        <div style="display:flex;gap:6px;">
          <button type="button" class="btn btn-sm ${f.view === "grid" ? "btn-primary" : ""}" data-items-view="grid">卡片格</button>
          <button type="button" class="btn btn-sm ${f.view === "table" ? "btn-primary" : ""}" data-items-view="table">列表视图</button>
        </div>
      </div>
      <div class="filter-pills">
        ${subTabs.map((s) => `<button type="button" class="fpill ${f.sub === s.id ? "active" : ""}" data-items-sub="${s.id}">${esc(s.label)}</button>`).join("")}
      </div>
      <div class="toolbar">
        <input id="itemsSearchInput" type="search" value="${esc(f.q)}" placeholder="搜索物品/建筑名称、DefName 或效果描述..." />
      </div>
      ${catPills}
      ${bodyHtml}
      <div class="pager">
        <span>第 <strong>${f.page}</strong> / ${totalPages} 页（点击任意词条可查看双向合成与用途！）</span>
        <div class="pager-btns">
          <button type="button" class="btn btn-sm" data-items-page="${Math.max(1, f.page - 1)}" ${f.page <= 1 ? "disabled" : ""}>上一页</button>
          <button type="button" class="btn btn-sm" data-items-page="${Math.min(totalPages, f.page + 1)}" ${f.page >= totalPages ? "disabled" : ""}>下一页</button>
        </div>
      </div>
    </section>`;
  }

  // 4. 招式与特性
  function renderMovesTab() {
    const f = state.moves;
    const q = f.q.trim().toLowerCase();
    const catLabel = { Physical: "物理", Special: "特殊", Status: "变化" };
    const kindLabel = { single: "单体攻击", aoe: "范围 AOE", buff: "自身强化", status: "异常干扰", heal: "治愈回复", weather: "改写天气" };

    if (f.sub === "trait") {
      const filtered = D.traits.filter((t) => {
        if (!q) return true;
        return `${t.label} ${t.defName} ${t.desc}`.toLowerCase().includes(q);
      });
      const totalPages = Math.max(1, Math.ceil(filtered.length / f.pageSize));
      if (f.page > totalPages) f.page = totalPages;
      const start = (f.page - 1) * f.pageSize;
      const pageList = filtered.slice(start, start + f.pageSize);

      return `<section class="panel">
        <div class="panel-header"><h2 class="panel-title">招式与特性百科</h2></div>
        <div class="filter-pills">
          <button type="button" class="fpill" data-moves-sub="move">全部招式 AbilityDef (${D.moves.length})</button>
          <button type="button" class="fpill active" data-moves-sub="trait">正作经典特性 (${D.traits.length})</button>
        </div>
        <div class="toolbar">
          <input id="movesSearchInput" type="search" value="${esc(f.q)}" placeholder="搜索特性名称、描述或 DefName..." />
        </div>
        <div class="wiki-table-wrap"><table class="wiki-table">
          <thead><tr><th>特性名称</th><th>DefName</th><th>效果描述</th><th>拥有物种数</th></tr></thead>
          <tbody>${pageList.map((t) => `
            <tr class="clickable" data-open-kind="trait" data-open-key="${esc(t.label)}">
              <td><strong>${esc(t.label)}</strong></td>
              <td class="mono">${esc(t.defName)}</td>
              <td>${linkify(t.desc)}</td>
              <td class="mono"><span class="pill pill-blue">${t.holders.length} 种</span></td>
            </tr>
          `).join("")}</tbody>
        </table></div>
        <div class="pager">
          <span>第 <strong>${f.page}</strong> / ${totalPages} 页（共 ${filtered.length} 项特性）</span>
          <div class="pager-btns">
            <button type="button" class="btn btn-sm" data-moves-page="${Math.max(1, f.page - 1)}" ${f.page <= 1 ? "disabled" : ""}>上一页</button>
            <button type="button" class="btn btn-sm" data-moves-page="${Math.min(totalPages, f.page + 1)}" ${f.page >= totalPages ? "disabled" : ""}>下一页</button>
          </div>
        </div>
      </section>`;
    }

    const filtered = D.moves.filter((m) => {
      if (f.type !== "all" && m.type !== f.type) return false;
      if (f.cat !== "all" && m.cat !== f.cat) return false;
      if (f.kind !== "all" && m.kind !== f.kind) return false;
      if (q) {
        const hay = `${m.label} ${m.defName} ${m.desc} ${m.type} ${m.hediff}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });
    const totalPages = Math.max(1, Math.ceil(filtered.length / f.pageSize));
    if (f.page > totalPages) f.page = totalPages;
    const start = (f.page - 1) * f.pageSize;
    const pageList = filtered.slice(start, start + f.pageSize);

    return `<section class="panel">
      <div class="panel-header"><h2 class="panel-title">招式与特性百科（共 ${filtered.length} 个招式）</h2></div>
      <div class="filter-pills">
        <button type="button" class="fpill active" data-moves-sub="move">全部招式 AbilityDef (${D.moves.length})</button>
        <button type="button" class="fpill" data-moves-sub="trait">正作经典特性 (${D.traits.length})</button>
      </div>
      <div class="toolbar">
        <input id="movesSearchInput" type="search" value="${esc(f.q)}" placeholder="搜索招式名称、效果、附带状态或 DefName..." />
        <select id="movesTypeSelect">
          <option value="all">全部属性</option>
          ${D.mechanics.types.map((t) => `<option value="${t}" ${f.type === t ? "selected" : ""}>${t}系</option>`).join("")}
        </select>
        <select id="movesCatSelect">
          <option value="all">物理/特殊/变化</option>
          <option value="Physical" ${f.cat === "Physical" ? "selected" : ""}>物理攻击</option>
          <option value="Special" ${f.cat === "Special" ? "selected" : ""}>特殊攻击</option>
          <option value="Status" ${f.cat === "Status" ? "selected" : ""}>变化/辅助</option>
        </select>
        <select id="movesKindSelect">
          <option value="all">全部技能形态</option>
          ${Object.entries(kindLabel).map(([k, v]) => `<option value="${k}" ${f.kind === k ? "selected" : ""}>${v}</option>`).join("")}
        </select>
      </div>
      <div class="wiki-table-wrap"><table class="wiki-table">
        <thead><tr><th>图标</th><th>招式名</th><th>属性</th><th>分类 / 形态</th><th>威力(原/Rim)</th><th>命中 / 冷却(t)</th><th>可学物种</th></tr></thead>
        <tbody>${pageList.map((m) => `
          <tr class="clickable" data-open-kind="move" data-open-key="${esc(m.shortId)}">
            <td><div class="entry-icon" style="width:32px;height:32px;">${imgWithFallback(m.icon, m.label, "", m.type.slice(0, 1))}</div></td>
            <td><strong>${esc(m.label)}</strong><div class="mono muted">${esc(m.defName)}</div></td>
            <td>${typeBadge(m.type)}</td>
            <td>${esc(catLabel[m.cat] || m.cat)} · ${esc(kindLabel[m.kind] || m.kind)}${m.aoe ? ` (R${m.aoe})` : ""}</td>
            <td class="mono">${m.officialPower || "-"} / ${m.power || "-"}${m.hits ? ` (${m.hits}段)` : ""}</td>
            <td class="mono">${m.acc === 0 ? "必中" : `${m.acc}%`} / ${m.cd}</td>
            <td class="mono"><span class="pill pill-neutral">${m.learners} 只</span></td>
          </tr>
        `).join("")}</tbody>
      </table></div>
      <div class="pager">
        <span>第 <strong>${f.page}</strong> / ${totalPages} 页（点击招式可查看全部可习得宝可梦）</span>
        <div class="pager-btns">
          <button type="button" class="btn btn-sm" data-moves-page="${Math.max(1, f.page - 1)}" ${f.page <= 1 ? "disabled" : ""}>上一页</button>
          <button type="button" class="btn btn-sm" data-moves-page="${Math.min(totalPages, f.page + 1)}" ${f.page >= totalPages ? "disabled" : ""}>下一页</button>
        </div>
      </div>
    </section>`;
  }

  // 5. 配方与科技
  function renderTechTreePanel() {
    const W = 196, H = 56, GX = 185, GY = 104, PADX = 16, PADY = 18;
    const nodePos = new Map();
    D.research.forEach((r) => {
      const px = Math.round(PADX + r.x * GX);
      const py = Math.round(PADY + (r.y - 0.1) * GY);
      nodePos.set(r.defName, { x: px, y: py });
    });

    const lines = [];
    D.research.forEach((r) => {
      const p2 = nodePos.get(r.defName);
      r.prereqs.forEach((pre) => {
        const p1 = nodePos.get(pre);
        if (!p1 || !p2) return;
        const x1 = p1.x + W, y1 = p1.y + H / 2;
        const x2 = p2.x, y2 = p2.y + H / 2;
        const active = r.defName === state.recipes.selectedTech || pre === state.recipes.selectedTech;
        lines.push(`<path d="M ${x1} ${y1} C ${x1 + 28} ${y1}, ${x2 - 28} ${y2}, ${x2} ${y2}" fill="none" stroke="${active ? "#D9383A" : "#B8C4D4"}" stroke-width="${active ? 2.5 : 1.5}" />`);
      });
    });

    const nodesHtml = D.research.map((r) => {
      const pos = nodePos.get(r.defName);
      const totalUnlocks = r.unlocksBuildings.length + r.unlocksRecipes.length + r.unlocksPlants.length + r.unlocksTerrains.length;
      return `<button type="button" class="tech-node ${state.recipes.selectedTech === r.defName ? "active" : ""}" style="left:${pos.x}px;top:${pos.y}px;" data-select-tech="${esc(r.defName)}">
        <div class="tech-node-title">${esc(r.label)}</div>
        <div class="tech-node-meta">${esc(r.techLevel)} · ${r.cost}pt · 解锁 ${totalUnlocks} 项</div>
      </button>`;
    }).join("");

    const sel = researchByDef.get(state.recipes.selectedTech) || D.research[0];
    const unlockChips = [
      ...sel.unlocksBuildings.map((d) => renderSlotChip(d)),
      ...sel.unlocksPlants.map((d) => renderSlotChip(d)),
      ...sel.unlocksTerrains.map((d) => renderSlotChip(d)),
      ...sel.unlocksRecipes.map((rd) => {
        const rc = recipeByDef.get(rd);
        return rc ? `<button type="button" class="link-btn" data-open-kind="recipe" data-open-key="${esc(rc.defName)}">🧪 ${esc(rc.label)}</button>` : "";
      })
    ].join("");

    return `<section class="panel">
      <div class="panel-header"><h2 class="panel-title">边缘营地 ${D.research.length} 项交互式科技树</h2><span class="muted">点击任意科技节点高亮连线并查看解锁清单</span></div>
      <div class="tech-tree-wrap">
        <div class="tech-tree-stage">
          <svg class="tech-tree-svg" viewBox="0 0 960 540">${lines.join("")}</svg>
          ${nodesHtml}
        </div>
      </div>
      <div class="feature-card" style="margin-top:14px;background:#FFF;">
        <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;margin-bottom:6px;">
          <h4 style="margin:0;">🔬 ${esc(sel.label)} <span class="mono muted">(${esc(sel.defName)})</span></h4>
          <span class="pill pill-blue">${esc(sel.techLevel)} · ${sel.cost} 研究点数</span>
        </div>
        <p style="margin-bottom:10px;">${esc(sel.desc)}</p>
        <div style="font-size:12.5px;margin-bottom:6px;"><strong>解锁建筑、树果与制作配方：</strong></div>
        <div style="display:flex;flex-wrap:wrap;gap:6px;">${unlockChips || '<span class="muted">基础机制解锁</span>'}</div>
      </div>
    </section>`;
  }

  function renderRecipesTab() {
    const f = state.recipes;
    const subTabs = `
      <div class="filter-pills">
        <button type="button" class="fpill ${f.sub === "recipes" ? "active" : ""}" data-recipes-sub="recipes">可视化合成配方 (${D.recipes.length})</button>
        <button type="button" class="fpill ${f.sub === "tech" ? "active" : ""}" data-recipes-sub="tech">研究科技树 (${D.research.length})</button>
      </div>`;

    if (f.sub === "tech") {
      return `<section class="panel"><div class="panel-header"><h2 class="panel-title">研究科技树与配方总览</h2></div>${subTabs}</section>${renderTechTreePanel()}`;
    }

    const q = f.q.trim().toLowerCase();
    const allUsers = [...new Set(D.recipes.flatMap((r) => r.users))];
    const filtered = D.recipes.filter((r) => {
      if (f.user !== "all" && !r.users.includes(f.user)) return false;
      if (f.research !== "all" && r.research !== f.research) return false;
      if (q) {
        const extraNames = [...r.ingredients.map(([d]) => resolveThingMeta(d).label), ...r.products.map(([d]) => resolveThingMeta(d).label)].join(" ");
        const hay = `${r.label} ${r.defName} ${r.desc} ${extraNames}`.toLowerCase();
        if (!hay.includes(q)) return false;
      }
      return true;
    });

    const totalPages = Math.max(1, Math.ceil(filtered.length / f.pageSize));
    if (f.page > totalPages) f.page = totalPages;
    const start = (f.page - 1) * f.pageSize;
    const pageList = filtered.slice(start, start + f.pageSize);

    return `<section class="panel">
      <div class="panel-header"><h2 class="panel-title">MC百科式可视化合成配方库（共 ${filtered.length} 条）</h2></div>
      ${subTabs}
      <div class="toolbar">
        <input id="recipesSearchInput" type="search" value="${esc(f.q)}" placeholder="搜索配方名称、原料名、产物名或 DefName..." />
        <select id="recipesUserSelect">
          <option value="all">全部制作工作台</option>
          ${allUsers.map((u) => {
            const b = buildingByDef.get(u);
            return `<option value="${esc(u)}" ${f.user === u ? "selected" : ""}>${esc(b ? b.label : u)}</option>`;
          }).join("")}
        </select>
        <select id="recipesResearchSelect">
          <option value="all">全部前置研究</option>
          ${D.research.map((rs) => `<option value="${esc(rs.defName)}" ${f.research === rs.defName ? "selected" : ""}>${esc(rs.label)}</option>`).join("")}
        </select>
      </div>
      <div class="recipe-grid">${pageList.map(renderRecipeCard).join("")}</div>
      <div class="pager">
        <span>第 <strong>${f.page}</strong> / ${totalPages} 页（点击原料或产物图标可无限互跳查用途）</span>
        <div class="pager-btns">
          <button type="button" class="btn btn-sm" data-recipes-page="${Math.max(1, f.page - 1)}" ${f.page <= 1 ? "disabled" : ""}>上一页</button>
          <button type="button" class="btn btn-sm" data-recipes-page="${Math.min(totalPages, f.page + 1)}" ${f.page >= totalPages ? "disabled" : ""}>下一页</button>
        </div>
      </div>
    </section>`;
  }

  // 6. 道馆联盟

  function renderGymGuidePanel() {
    const gg = D.mechanics.gymGuide;
    if (!gg) return "";
    const trials = (gg.trials || []).map((t) => `
      <div class="feature-card">
        <h4>${esc(t.tier)}道馆试炼</h4>
        <p><strong>对手：</strong>${linkify(t.team)}</p>
        <p class="muted" style="margin-bottom:0;"><strong>奖励：</strong>${linkify(t.reward)}</p>
      </div>`).join("");
    return `
      <div class="feature-card" style="margin-bottom:12px;background:#FFF8F6;border-color:#F6C8C9;">
        <h4>🏟️ 道馆系统总览</h4>
        <p>${linkify(gg.intro)}</p>
        <p class="muted" style="margin-bottom:0;">${linkify(gg.trialNote)}</p>
      </div>
      <div class="feature-grid" style="margin-bottom:12px;">${trials}</div>
      <div class="feature-grid" style="margin-bottom:12px;">
        <div class="feature-card"><h4>🏆 九大地区 129 关联赛</h4><p>${linkify(gg.league.regions)}</p><p>${linkify(gg.league.start)}</p><p>${linkify(gg.league.battle)}</p><p class="muted" style="margin-bottom:0;">${linkify(gg.league.rewards)}</p></div>
        <div class="feature-card"><h4>🗼 无限对战塔</h4><p>${linkify(gg.tower.formula)}</p><p>${linkify(gg.tower.boss)}</p><p class="muted" style="margin-bottom:0;">${linkify(gg.tower.rewards)}</p></div>
      </div>
      <div style="display:flex;gap:6px;flex-wrap:wrap;margin-bottom:12px;">${(gg.rewards || []).map((r) => `<span class="pill pill-blue">${esc(r)}</span>`).join("")}</div>
    `;
  }

  function renderLeagueTab() {
    const f = state.league;
    const q = f.q.trim().toLowerCase();
    const curRegion = D.league.find((r) => r.regionId === f.region) || D.league[0];
    const stages = (q ? D.league.flatMap((r) => r.stages.map((st) => ({ ...st, regionLabel: r.label }))) : curRegion.stages)
      .filter((st) => {
        if (!q) return true;
        const hay = `${st.trainerName} ${st.stageTypeLabel} ${st.stageId} ${st.party.map((p) => p.label).join(" ")}`.toLowerCase();
        return hay.includes(q);
      });

    return `<section class="panel" id="leagueSection">
      <div class="panel-header"><h2 class="panel-title">九大地区 129 关道馆联盟与无限对战塔</h2></div>
      ${renderGymGuidePanel()}
      <div class="feature-card" style="margin-bottom:12px;">
        <h4>🗼 孤岛道馆 · 无限对战塔与冠军试炼</h4>
        <p>在【孤岛道馆】（<span class="mono">PKC_IslandGym</span>）可挑战初级/中级/高级三阶岛内试炼、全部 <strong>9</strong> 大地区共计 <strong>129</strong> 场正规联赛（已全量校验阵容非空合法），或进入无限对战塔攀爬高层——每逢第 5 层必战★霸主传说/准神头目并保底获赠【金色王冠】与【大师球】！</p>
      </div>
      <div class="filter-pills">
        ${D.league.map((r) => `
          <button type="button" class="fpill ${f.region === r.regionId ? "active" : ""}" data-league-region="${esc(r.regionId)}">
            ${esc(r.label)} (${r.stages.length})
          </button>
        `).join("")}
      </div>
      <div class="toolbar">
        <input id="leagueSearchInput" type="search" value="${esc(f.q)}" placeholder="跨全部 9 区搜索训练家、馆主、冠军或出战宝可梦..." />
      </div>
      ${stages.map((st, idx) => `
        <div class="stage-card">
          <div style="display:flex;align-items:center;justify-content:space-between;gap:8px;flex-wrap:wrap;">
            <div>
              <strong>#${idx + 1} ${esc(st.trainerName)}</strong>
              <span class="pill ${st.isLeague ? "pill-red" : "pill-blue"}" style="margin-left:6px;">${esc(st.stageTypeLabel)}</span>
              ${st.regionLabel ? `<span class="pill pill-neutral" style="margin-left:4px;">${esc(st.regionLabel)}</span>` : ""}
            </div>
            <span class="mono muted">${esc(st.stageId)}</span>
          </div>
          <div class="stage-party">
            ${st.party.map((pm) => {
              const sp = speciesByDef.get(pm.defName);
              const imgHtml = sp ? imgWithFallback(spriteUrl(sp.tex, "south"), pm.label, "pixel-img", "") : "";
              return `<button type="button" class="party-mon" data-open-kind="species" data-open-key="${esc(pm.defName)}">
                ${imgHtml}
                <span>${esc(pm.label)}</span>
                <span class="mono muted">Lv.${pm.lv}</span>
              </button>`;
            }).join("")}
          </div>
        </div>
      `).join("")}
    </section>`;
  }

  // 7. 机制与攻略
  function renderGuideTab() {
    const g = state.guide;
    const mult = getEffectiveness(g.atkType, g.defType1, g.defType2);
    const multLabel = mult === 0 ? "0× 完全免疫" : (mult === 4 ? "4× 双重弱点！" : (mult === 2 ? "2× 效果绝佳" : (mult === 0.5 ? "0.5× 效果微弱" : (mult === 0.25 ? "0.25× 双重抗性" : "1× 正常倍率"))));
    const multCls = mult === 4 ? "mult-4" : (mult === 2 ? "mult-2" : (mult === 0.5 ? "mult-05" : (mult === 0.25 ? "mult-025" : (mult === 0 ? "mult-0" : ""))));

    const hq = g.hediffQ.trim().toLowerCase();
    const filteredHediffs = D.hediffs.filter((h) => !hq || `${h.label} ${h.defName} ${h.desc}`.toLowerCase().includes(hq));

    return `
      <section class="panel" id="typeCalcSection">
        <div class="panel-header"><h2 class="panel-title">交互式 18 属性克制计算器（源码同步验证）</h2></div>
        <div class="calc-box">
          <div style="display:flex;flex-wrap:wrap;gap:12px;align-items:center;">
            <label>攻击招式属性：
              <select id="calcAtkSelect">
                ${D.mechanics.types.map((t) => `<option value="${t}" ${g.atkType === t ? "selected" : ""}>${t}</option>`).join("")}
              </select>
            </label>
            <label>防守方主属性：
              <select id="calcDef1Select">
                ${D.mechanics.types.map((t) => `<option value="${t}" ${g.defType1 === t ? "selected" : ""}>${t}</option>`).join("")}
              </select>
            </label>
            <label>防守方副属性：
              <select id="calcDef2Select">
                <option value="">（无副属性）</option>
                ${D.mechanics.types.map((t) => `<option value="${t}" ${g.defType2 === t ? "selected" : ""}>${t}</option>`).join("")}
              </select>
            </label>
          </div>
          <div class="calc-result">
            <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;">
              ${typeBadge(g.atkType)} <span>攻击</span> ${typeBadge(g.defType1)} ${g.defType2 ? typeBadge(g.defType2) : ""}
              <span>⇒</span>
              <span class="pill ${multCls}" style="font-size:13px;padding:4px 12px;">${multLabel}</span>
            </div>
            <div style="margin-top:10px;font-size:12px;" class="muted">全 18 攻击属性对该防线（${esc(g.defType1)}${g.defType2 ? "/" + esc(g.defType2) : ""}）打击倍率矩阵：</div>
            <div class="matrix-grid">
              ${D.mechanics.types.map((at) => {
                const em = getEffectiveness(at, g.defType1, g.defType2);
                const cls = em === 4 ? "mult-4" : (em === 2 ? "mult-2" : (em === 0.5 ? "mult-05" : (em === 0.25 ? "mult-025" : (em === 0 ? "mult-0" : ""))));
                return `<div class="matrix-cell ${cls}"><span>${typeBadge(at)}</span><span class="mono">${em}×</span></div>`;
              }).join("")}
            </div>
            <div style="margin-top:12px;display:flex;flex-wrap:wrap;gap:6px;align-items:center;">
              <span class="muted" style="font-size:12px;">属性小图标：</span>
              ${D.mechanics.types.map((t) => `<span class="pill pill-neutral" style="font-size:11px;"><img class="type-small-icon" src="../Textures/UI/Types/${TYPE_ICON_NAMES[t]}.png" alt="${esc(t)}" loading="lazy" />${esc(t)}</span>`).join("")}
            </div>
          </div>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">九大元素物理连携、状态连招与天气倍率</h2></div>
        <div class="feature-grid" style="margin-bottom:14px;">
          ${D.mechanics.weatherCombos.map((w) => `<div class="feature-card"><h4>⛅ ${esc(w.weather)}</h4><p>${linkify(w.effect)}</p></div>`).join("")}
        </div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>连携效果</th><th>触发条件</th><th>伤害倍率</th><th>附加战术收益</th></tr></thead>
            <tbody>${D.mechanics.elementalCombos.map((c) => `
              <tr><td><strong>${esc(c.name)}</strong></td><td>${linkify(c.cond)}</td><td class="mono"><span class="pill pill-red">${esc(c.mult)}</span></td><td>${linkify(c.effect)}</td></tr>
            `).join("")}</tbody>
          </table>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">7 大主力编队流派光环 &amp; 4 套 AI 战术模板</h2></div>
        <div class="wiki-table-wrap" style="margin-bottom:14px;">
          <table class="wiki-table">
            <thead><tr><th>流派阵型</th><th>组队前置条件</th><th>全局光环增益</th></tr></thead>
            <tbody>${D.mechanics.squadSynergies.map((sq) => `<tr><td><strong>${esc(sq.name)}</strong></td><td>${linkify(sq.req)}</td><td>${linkify(sq.bonus)}</td></tr>`).join("")}</tbody>
          </table>
        </div>
        <div class="feature-grid">
          ${D.mechanics.aiTactics.map((ai) => `<div class="feature-card"><h4>战术 ${ai.id}：${esc(ai.name)}</h4><p>${esc(ai.desc)}</p></div>`).join("")}
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">8 大营地双人共鸣 &amp; 13 项自动分工 &amp; 18 属性生存生态</h2></div>
        <div class="wiki-table-wrap" style="margin-bottom:14px;">
          <table class="wiki-table">
            <thead><tr><th>共鸣名称</th><th>属性搭档</th><th>实装加成效果</th></tr></thead>
            <tbody>${D.mechanics.campPairSynergies.map((p) => `<tr><td><strong>${esc(p.name)}</strong></td><td>${esc(p.pair)}</td><td>${linkify(p.effect)}</td></tr>`).join("")}</tbody>
          </table>
        </div>
        <h4 style="margin:12px 0 8px;">13 项营地自动分工任务（含 CanReserve 防并发冲突保护）</h4>
        <div class="feature-grid" style="margin-bottom:14px;">
          ${D.mechanics.campWorks.map((wk) => `<div class="feature-card"><h4>${esc(wk.label)} <span class="mono muted">(${esc(wk.key)})</span></h4><p>${linkify(wk.desc)}</p></div>`).join("")}
        </div>
        <h4 style="margin:12px 0 8px;">全 18 属性本土化生存生态亮点</h4>
        <div class="feature-grid">
          ${D.mechanics.typeEcology.map((te) => `<div class="feature-card"><h4>${typeBadge(te.type.split(" ")[0])} ${esc(te.type)}系生态</h4><p>${linkify(te.desc)}</p></div>`).join("")}
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">历代四大觉醒爆发、25 性格速查与大地图秘传外交</h2></div>
        <div class="feature-grid" style="margin-bottom:14px;">
          <div class="feature-card"><h4>💎 Mega 超级进化</h4><p>已实装 <strong>${D.mechanics.gimmicks.mega.length}</strong> 个形态（含 X/Y 喷火龙与超梦等），大幅强化三围并切换专属 Mega 特性，支持与极巨/太晶启用硬互斥规则。</p></div>
          <div class="feature-card"><h4>🌋 极巨化 &amp; 超极巨化</h4><p>全物种通用 18 属性极巨场域效果，另含 <strong>${D.mechanics.gimmicks.gmaxCount}</strong> 种宝可梦专享专属超极巨招式（如超极巨极光旋律展开全队双墙）。</p></div>
          <div class="feature-card"><h4>✨ 太晶化 &amp; 专属 Z 招式</h4><p>太晶化覆写防御/本系攻击属性加成；已实装 <strong>${D.mechanics.gimmicks.exclusiveZ.length}</strong> 种专属 Z 招式（如皮卡丘千万伏特）与全 18 属性 Z 必杀。</p></div>
          <div class="feature-card"><h4>🕊️ 飞空/瞬移与联盟外交</h4><p>Lv.30+ 飞行/龙系通过【飞空术】空投粮药精灵球至商队；超能系【瞬间移动】一键撤回全商队；【远征派遣所】移交偷猎俘虏换取银两并可呼叫 9 舱护林员空降增援。</p></div>
          <div class="feature-card"><h4>🌌 特殊觉醒形态</h4><p>${(D.mechanics.gimmicks.specialAwakens || []).map(esc).join("、")}</p></div>
        </div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>性格</th><th>正向修正</th><th>负向修正</th><th>闲暇日常行为分组</th></tr></thead>
            <tbody>${D.mechanics.natures.map((n) => `<tr><td><strong>${esc(n.name)}</strong></td><td class="mono">${esc(n.plus)}</td><td class="mono">${esc(n.minus)}</td><td><span class="pill pill-neutral">${esc(n.group)}</span></td></tr>`).join("")}</tbody>
          </table>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">营地生态、秘传外交与宝可梦多编队</h2></div>
        <div class="feature-grid">
          <div class="feature-card"><h4>🍂 四季迁徙</h4><p>随春夏秋冬轮转，系统周期性地把应季野生宝可梦吸引到岛屿边缘；不同季节出现的物种与数量不同。</p></div>
          <div class="feature-card"><h4>🌿 不杀生温和采集</h4><p>绵羊剪毛、大奶罐挤奶、毒蔷薇采花粉、吉利蛋拾蛋、三蜜蜂采蜜、虫系产柔丝，全程无伤、无仇恨。</p></div>
          <div class="feature-card"><h4>🐣 野生族群护幼</h4><p>攻击野生一阶幼体会就近唤醒 2 只高阶同系成年伙伴赶来护幼反击；只针对主动攻击者，不误伤中立动物。</p></div>
          <div class="feature-card"><h4>🕊️ 秘传技·飞空术</h4><p>Lv.30+ 飞行/龙系伙伴可从基地库存向大地图商队空投粮食、药品与精灵球，解决远征补给。</p></div>
          <div class="feature-card"><h4>🌀 秘传技·瞬间移动</h4><p>Lv.30+ 超能系伙伴一键把大地图商队连人带物安全撤回主基地，避免远征团灭。</p></div>
          <div class="feature-card"><h4>🤝 联盟外交</h4><p>通过【远征派遣所】移交偷猎战俘换取白银与联盟好感；高好感或道馆通关 5 场后可呼叫 9 舱护林员空降增援。</p></div>
          <div class="feature-card"><h4>🌦️ 气象调谐与堆肥</h4><p>【基地气象调谐台】在通电且拥有对应属性伙伴时可祈雨、降雪、放晴、散雾；【生态堆肥池】催化周边作物生长。</p></div>
          <div class="feature-card"><h4>🎖️ 宝可梦编队（原版自由编组）</h4><p>取消 6 人上限，可创建多个编队并独立计算阵型共鸣；同一只宝可梦可同时加入多个编队。支持新建/重命名/删除编队、一键框选、主动迎敌、跟随主人、原地坚守、一键收回/放出、全队太晶化、全队切换 AI 战术与营地打工开关。旧 6 人存档自动迁移为第 1 编队。</p></div>
          <div class="feature-card"><h4>🩺 高强连战劳损</h4><p>连续激战会产生轻度劳损；经医疗或宝可梦中心康复后，反哺亲密度与医疗经验，形成“战斗—护理—成长”循环。</p></div>
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">8 条传说远征</h2><span class="pill pill-red">地图边缘召唤</span></div>
        <p style="margin-top:0;">每条远征对应一只传说宝可梦：选择目标后，它会在地图边缘出现，并同步对应天气；击败或收服即可完成本次远征。</p>
        <div class="feature-grid">
          ${D.mechanics.legendaryRoutes.map((r) => {
            const sp = speciesByDef.get(r.kind);
            const thumb = sp
              ? `<div style="width:104px;height:104px;flex:0 0 104px;display:flex;align-items:center;justify-content:center;background:var(--bg-muted);border-radius:8px;">${imgWithFallback(spriteUrl(sp.tex, "south"), sp.label, "pixel-img", sp.label.slice(0, 2))}</div>`
              : "";
            return `<div class="feature-card" style="display:flex;gap:12px;align-items:flex-start;background:#FFFDF8;border-color:#EAD7A8;">
              ${thumb}
              <div style="min-width:0;flex:1;">
                <h4 style="margin:0 0 4px;">${esc(r.label)}</h4>
                <p style="margin:0 0 6px;">${linkify(r.desc || "")}</p>
                <div style="display:flex;flex-wrap:wrap;gap:6px;">
                  <span class="pill pill-neutral">目标：<span class="mono">${esc(r.kind)}</span></span>
                  <span class="pill pill-blue">天气：${esc(r.weather)}</span>
                </div>
              </div>
            </div>`;
          }).join("")}
        </div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">模组战斗与增益状态速查（HediffDef 共 ${D.hediffs.length} 项）</h2></div>
        <div class="toolbar">
          <input id="hediffSearchInput" type="search" value="${esc(g.hediffQ)}" placeholder="筛选状态名或 HediffDef..." />
        </div>
        <div class="wiki-table-wrap"><table class="wiki-table">
          <thead><tr><th>状态名称</th><th>DefName</th><th>性质</th><th>说明</th></tr></thead>
          <tbody>${filteredHediffs.map((h) => `
            <tr class="clickable" data-open-kind="hediff" data-open-key="${esc(h.defName)}">
              <td><strong>${esc(h.label)}</strong></td>
              <td class="mono">${esc(h.defName)}</td>
              <td><span class="pill ${h.isBad ? "pill-red" : "pill-green"}">${h.isBad ? "负面/减益" : "增益/状态"}</span></td>
              <td>${linkify(h.desc)}</td>
            </tr>
          `).join("")}</tbody>
        </table></div>
      </section>

      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">殖民者心情记忆（ThoughtDef 共 ${D.thoughts.length} 项）</h2></div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>记忆标题</th><th>DefName</th><th>心情修正</th><th>持续天数</th><th>说明</th></tr></thead>
            <tbody>${D.thoughts.map((t) => `
              <tr>
                <td><strong>${esc(t.label)}</strong></td>
                <td class="mono">${esc(t.defName)}</td>
                <td class="mono" style="color:${t.mood >= 0 ? '#166534' : '#B42318'};">${t.mood > 0 ? '+' + t.mood : t.mood}</td>
                <td class="mono">${t.durDays}</td>
                <td>${linkify(t.desc)}</td>
              </tr>`).join("")}</tbody>
          </table>
        </div>
      </section>
    `;
  }

  // 8. 全量图库（25,131 张 Mod PNG 100% 展示）
  const GALLERY_DIR_LABELS = {
    all: "全部朝向 / 形态",
    south: "南 / 正面 (_south)",
    east: "东 / 右侧 (_east)",
    north: "北 / 背面 (_north)",
    west: "西 / 左侧 (_west)",
    sheet: "512×1024 四态动作图集",
    portrait: "256×256 图鉴头像",
    pack: "负重驮包 (PokemonPack)",
    dessicated: "枯骨形态 (Dessicated)",
    immature: "植物未成熟幼苗",
    single: "单向图标 / 特效帧 / UI"
  };

  function renderGalleryTab() {
    if (!G || !G.rows || !G.rows.length) {
      return '<section class="panel"><div class="panel-header"><h2 class="panel-title">🖼️ 全量图库</h2></div><p class="muted">未加载到 window.PKC_GALLERY_DATA，请运行 node tools/build_wiki_data.mjs 生成 data/gallery_data.js。</p></section>';
    }
    const g = state.gallery;
    const dirs = G.dirs || [];
    const curCat = g.cat || "all";
    const visibleDirs = dirs.filter((d) => d.count > 0 && (curCat === "all" || d.catId === curCat));
    if (g.dir !== "all" && !visibleDirs.some((d) => d.id === g.dir)) {
      g.dir = "all";
    }
    const vfxSubDirObj = g.dir === "effects" || (curCat === "vfx" && g.dir === "all");
    const qLower = (g.q || "").trim().toLowerCase();
    const matched = [];
    for (let i = 0; i < G.rows.length; i++) {
      const r = G.rows[i];
      const d = dirs[r[0]];
      if (!d) continue;
      if (curCat !== "all" && d.catId !== curCat) continue;
      if (g.dir !== "all" && d.id !== g.dir) continue;
      if (g.dirFilter !== "all" && r[4] !== g.dirFilter) continue;
      if (g.vfxSet !== "all" && vfxSubDirObj) {
        if (!r[1].toLowerCase().includes(g.vfxSet.toLowerCase())) continue;
      }
      if (qLower) {
        const hay = `${r[2]} ${r[1]} ${d.label}`.toLowerCase();
        if (!hay.includes(qLower)) continue;
      }
      matched.push(r);
    }

    const total = matched.length;
    const pageSize = Math.max(24, Number(g.pageSize) || 120);
    const totalPages = Math.max(1, Math.ceil(total / pageSize));
    const page = Math.min(Math.max(1, g.page || 1), totalPages);
    g.page = page;
    const startIdx = (page - 1) * pageSize;
    const slice = matched.slice(startIdx, startIdx + pageSize);

    const catPillsHtml = [
      `<button type="button" class="gallery-cat-pill ${curCat === "all" ? "active" : ""}" data-gallery-cat="all">🖼️ 全量总览 <span class="cnt">${G.total.toLocaleString()}</span></button>`,
      ...(G.categories || []).map((c) => `
        <button type="button" class="gallery-cat-pill ${curCat === c.id ? "active" : ""}" data-gallery-cat="${esc(c.id)}">
          <span>${c.icon} ${esc(c.label)}</span>
          <span class="cnt">${c.count.toLocaleString()}</span>
        </button>`)
    ].join("");

    const vfxSets = (D.mechanics.assetStats && D.mechanics.assetStats.vfx && D.mechanics.assetStats.vfx.sets) || [];
    const vfxBarHtml = vfxSubDirObj ? `
      <div class="gallery-toolbar" style="margin-top:-4px;">
        <span class="muted" style="font-size:12px;">💥 VfxFrames 特效帧子集：</span>
        <button type="button" class="dir-btn ${g.vfxSet === "all" ? "active" : ""}" data-gallery-vfxset="all">全部特效组</button>
        ${vfxSets.map((vs) => `<button type="button" class="dir-btn ${g.vfxSet === vs ? "active" : ""}" data-gallery-vfxset="${esc(vs)}">${esc(vs)}</button>`).join("")}
      </div>` : "";

    const renderPager = () => `
      <div class="pagination-bar" style="display:flex;flex-wrap:wrap;gap:8px;align-items:center;justify-content:space-between;margin:10px 0;">
        <span class="muted" style="font-size:12.5px;">共匹配 <strong>${total.toLocaleString()}</strong> / ${G.total.toLocaleString()} 张图片（第 <strong>${page}</strong> / ${totalPages} 页）</span>
        <div style="display:flex;gap:6px;align-items:center;">
          <button type="button" class="btn btn-sm" data-gallery-page="1" ${page <= 1 ? "disabled" : ""}>首页</button>
          <button type="button" class="btn btn-sm" data-gallery-page="${Math.max(1, page - 1)}" ${page <= 1 ? "disabled" : ""}>上一页</button>
          <button type="button" class="btn btn-sm" data-gallery-page="${Math.min(totalPages, page + 1)}" ${page >= totalPages ? "disabled" : ""}>下一页</button>
          <button type="button" class="btn btn-sm" data-gallery-page="${totalPages}" ${page >= totalPages ? "disabled" : ""}>末页</button>
        </div>
      </div>`;

    const cardsHtml = slice.map((r) => {
      const d = dirs[r[0]];
      const src = `../${d.prefix}${r[1]}`;
      const openRef = r[3] || "";
      const refParts = openRef ? openRef.split(":") : [];
      const refBtn = refParts.length >= 2
        ? `<button type="button" class="link-btn" style="font-size:11px;padding:1px 6px;" data-open-kind="${esc(refParts[0])}" data-open-key="${esc(refParts.slice(1).join(":"))}">词条 ➜</button>`
        : "";
      const isPixel = /Pokemon|AnimSheets|Effects|Mote|UI|Item|Plant|Terrain|VfxFrames/i.test(d.prefix + r[1]);
      return `
        <div class="gallery-card">
          <div class="gallery-thumb ${g.checker ? "checker-bg" : ""}">
            <img src="${esc(src)}" alt="${esc(r[2])}" class="${isPixel ? "pixel-img" : ""}" data-allow-zoom="1" loading="lazy" />
          </div>
          <div class="gallery-card-title" title="${esc(r[2])}">${esc(r[2])}</div>
          <div class="gallery-card-sub" title="${esc(d.prefix + r[1])}">${esc(r[1])}</div>
          <div class="gallery-card-foot">
            <span class="pill pill-neutral" style="font-size:10px;padding:1px 5px;">${esc(r[4])}</span>
            ${refBtn}
          </div>
        </div>`;
    }).join("");

    return `
      <section class="panel">
        <div class="panel-header">
          <h2 class="panel-title">🖼️ RimPoke 全量贴图图库</h2>
          <span class="pill pill-green">共 ${G.total.toLocaleString()} 张 .png · 零遗漏展示</span>
        </div>
        <p style="margin-top:0;color:var(--ink-secondary);font-size:13px;">
          自动扫描模组根目录下的 <strong>${dirs.filter((x) => x.count > 0).length}</strong> 个贴图子目录（含标清/HD/闪光/性别/特殊形态/512×1024 四态动作图集/驮包/枯骨/VfxFrames 特效帧/建筑四向/服饰穿戴/树果幼苗/UI/封面）。点击任意缩略图均可高清放大并拖拽缩放。
        </p>
        <div class="gallery-cat-pills">${catPillsHtml}</div>
        <div class="gallery-toolbar">
          <input id="gallerySearchInput" type="search" value="${esc(g.q)}" placeholder="检索中文名、形态、文件或路径（如 喷火龙 / 轻飘飘 / 橙橙果 / ETFX129）..." style="flex:1;min-width:220px;" />
          <select id="galleryDirSelect">
            <option value="all" ${g.dir === "all" ? "selected" : ""}>全部子目录 (${visibleDirs.length} 个)</option>
            ${visibleDirs.map((d) => `<option value="${esc(d.id)}" ${g.dir === d.id ? "selected" : ""}>${esc(d.label)} (${d.count.toLocaleString()})</option>`).join("")}
          </select>
          <select id="galleryDirFilterSelect">
            ${Object.entries(GALLERY_DIR_LABELS).map(([k, lbl]) => `<option value="${k}" ${g.dirFilter === k ? "selected" : ""}>${esc(lbl)}</option>`).join("")}
          </select>
          <select id="galleryPageSizeSelect">
            ${[60, 120, 240].map((n) => `<option value="${n}" ${pageSize === n ? "selected" : ""}>每页 ${n} 张</option>`).join("")}
          </select>
          <div style="display:flex;gap:4px;">
            <button type="button" class="dir-btn ${g.size === "sm" ? "active" : ""}" data-gallery-size="sm">小图</button>
            <button type="button" class="dir-btn ${g.size === "md" ? "active" : ""}" data-gallery-size="md">中图</button>
            <button type="button" class="dir-btn ${g.size === "lg" ? "active" : ""}" data-gallery-size="lg">大图</button>
            <button type="button" class="dir-btn ${g.checker ? "active" : ""}" data-gallery-checker="1">棋盘底</button>
            ${(g.q || g.cat !== "all" || g.dir !== "all" || g.dirFilter !== "all" || g.vfxSet !== "all")
              ? '<button type="button" class="dir-btn" data-gallery-reset="1">重置筛选</button>'
              : ""}
          </div>
        </div>
        ${vfxBarHtml}
        ${renderPager()}
        ${slice.length ? `<div class="gallery-grid size-${esc(g.size)}">${cardsHtml}</div>` : '<div class="feature-card"><p class="muted" style="margin:0;">当前筛选条件下暂无匹配图片，请尝试放宽筛选或重置条件。</p></div>'}
        ${renderPager()}
      </section>
    `;
  }

  // 9. 配置与参数
  function renderConfigTab() {
    return `
      <section class="panel">
        <div class="panel-header"><h2 class="panel-title">Mod 全部 ${D.mechanics.settings.length} 项配置开关与参数说明（ModSettings）</h2></div>
        <div class="wiki-table-wrap">
          <table class="wiki-table">
            <thead><tr><th>选项名称</th><th>类型</th><th>默认值</th><th>范围</th><th>说明</th></tr></thead>
            <tbody>${D.mechanics.settings.map((s) => `
              <tr>
                <td><strong>${esc(s.name)}</strong><div class="mono muted">${esc(s.key)}</div></td>
                <td><span class="pill ${s.type === "滑块" ? "pill-blue" : "pill-neutral"}">${esc(s.type)}</span></td>
                <td class="mono">${esc(s.defaultVal)}</td>
                <td class="mono">${esc(s.range)}</td>
                <td>${linkify(s.desc)}</td>
              </tr>
            `).join("")}</tbody>
          </table>
        </div>
      </section>
    `;
  }

  // ==================== MC百科词条详情弹窗 ====================
  function openEntry(kind, key, pushHistory = true) {
    if (pushHistory) {
      const top = state.modalStack[state.modalStack.length - 1];
      if (!top || top.kind !== kind || top.key !== key) {
        state.modalStack.push({ kind, key });
      }
    }
    const modal = document.getElementById("entryModalBackdrop");
    const backBtn = document.getElementById("modalBackBtn");
    const titleEl = document.getElementById("modalTitle");
    const copyBtn = document.getElementById("modalCopyBtn");
    const bodyEl = document.getElementById("modalBody");

    backBtn.classList.toggle("hidden", state.modalStack.length <= 1);
    copyBtn.dataset.copyVal = key;

    if (kind === "species") {
      const s = speciesByDef.get(key) || speciesByKey.get(key);
      if (!s) return;
      titleEl.textContent = `#${String(s.id).padStart(4, "0")} ${s.label} (${s.defName})`;
      copyBtn.dataset.copyVal = s.defName;
      bodyEl.innerHTML = renderSpeciesDetail(s);
    } else if (kind === "item" || kind === "building" || kind === "plant" || kind === "terrain") {
      const obj = kind === "item" ? itemByDef.get(key)
        : (kind === "building" ? buildingByDef.get(key)
          : (kind === "plant" ? plantByDef.get(key) : terrainByDef.get(key)));
      if (!obj) return;
      titleEl.textContent = `${obj.label} (${obj.defName})`;
      bodyEl.innerHTML = renderThingDetail(kind, obj);
    } else if (kind === "move") {
      const m = moveByShort.get(key) || moveByShort.get(key.replace(/^PKC_Ab_/, ""));
      if (!m) return;
      titleEl.textContent = `招式：${m.label} (${m.defName})`;
      copyBtn.dataset.copyVal = m.defName;
      bodyEl.innerHTML = renderMoveDetail(m);
    } else if (kind === "trait") {
      const t = traitByLabel.get(key) || D.traits.find((x) => x.defName === key);
      if (!t) return;
      titleEl.textContent = `特性：${t.label} (${t.defName})`;
      copyBtn.dataset.copyVal = t.defName;
      bodyEl.innerHTML = renderTraitDetail(t);
    } else if (kind === "research") {
      const r = researchByDef.get(key);
      if (!r) return;
      titleEl.textContent = `科技：${r.label} (${r.defName})`;
      bodyEl.innerHTML = renderResearchDetail(r);
    } else if (kind === "recipe") {
      const rc = recipeByDef.get(key);
      if (!rc) return;
      titleEl.textContent = `合成配方：${rc.label}`;
      bodyEl.innerHTML = renderRecipeCard(rc);
    } else if (kind === "hediff") {
      const hd = hediffByDef.get(key);
      if (!hd) return;
      titleEl.textContent = `状态：${hd.label} (${hd.defName})`;
      bodyEl.innerHTML = `<div class="feature-card" style="background:#FFF;">
        <div style="display:flex;gap:8px;align-items:center;margin-bottom:8px;">
          <span class="pill ${hd.isBad ? "pill-red" : "pill-green"}">${hd.isBad ? "负面异常状态" : "增益状态"}</span>
          ${hd.dur ? `<span class="pill pill-neutral">持续时长(ticks)：${esc(hd.dur)}</span>` : ""}
        </div>
        <p>${esc(hd.desc)}</p>
      </div>`;
    }

    modal.classList.remove("hidden");
    bodyEl.scrollTop = 0;
  }

  function renderSpeciesDetail(s) {
    const defProf = calcDefenseProfile(s.t1, s.t2);
    const statNames = ["HP", "物攻", "物防", "特攻", "特防", "速度"];
    const statColors = ["#EF4444", "#F97316", "#EAB308", "#3B82F6", "#10B981", "#EC4899"];
    const megaForms = D.mechanics.gimmicks.mega.filter((m) => m.key === s.speciesKey);
    const gmaxForm = (D.mechanics.gimmicks.gmaxList || []).find((g) => g.key === s.speciesKey);
    const exclZ = D.mechanics.gimmicks.exclusiveZ.find((z) => z.key === s.speciesKey);
    const weatherLabel = { Clear: "晴朗", Fog: "雾尘", SnowGentle: "小雪", Rain: "雨天" };
    const megaAsForms = megaForms.map((m) => ({
      formId: m.formId,
      label: m.label,
      category: "Mega 超级进化",
      types: m.types,
      type1: m.type1 || (m.types || "").split("/")[0] || "",
      type2: m.type2 || (m.types || "").split("/")[1] || "",
      tint: m.tint || "",
      tex: m.tex || "",
      shinyTex: m.shinyTex || "",
      portrait: m.portrait || "",
      animSheet: m.animSheet || "",
      animSheetShiny: m.animSheetShiny || "",
      ability: m.ability,
      phyMult: m.atkMult,
      spAMult: m.spAMult,
      defMult: m.defMult,
      scaleMult: 1,
      moves: [],
      dynamicMoveType: "",
      trigger: `使用「Mega进化」指令激活${m.weather ? `；激活时天气转为${weatherLabel[m.weather] || m.weather}` : ""}；持续 6.0～7.2 小时，冷却 10 小时`
    }));
    const gmaxAsForm = gmaxForm ? {
      formId: `gmax_${s.speciesKey}`,
      label: "超极巨化",
      category: "超极巨化",
      types: `${s.t1}${s.t2 ? "/" + s.t2 : ""}`,
      type1: s.t1,
      type2: s.t2,
      tint: gmaxForm.tint || "",
      tex: gmaxForm.tex || "",
      shinyTex: gmaxForm.shinyTex || "",
      portrait: gmaxForm.portrait || "",
      animSheet: gmaxForm.animSheet || "",
      animSheetShiny: gmaxForm.animSheetShiny || "",
      ability: "沿用原特性",
      phyMult: 1,
      spAMult: 1,
      defMult: 1,
      scaleMult: 1.85,
      moves: [gmaxForm.move],
      dynamicMoveType: gmaxForm.type,
      trigger: "使用「极巨化」指令激活；持续约 0.9 小时，冷却 10.4 小时；造成伤害后触发极巨场域/超极巨专属效果"
    } : null;
    const specialForms = [...(s.specialForms || []), ...megaAsForms, ...(gmaxAsForm ? [gmaxAsForm] : [])];
    const renderSpecialFormsSection = () => {
      if (!specialForms.length) return "";
      const cardsHtml = specialForms.map((sf, sfIdx) => {
        const tBadges = sf.type1
          ? `${typeBadge(sf.type1)}${sf.type2 ? " " + typeBadge(sf.type2) : ""}`
          : (sf.types ? `<span class="pill pill-neutral">${esc(sf.types)}</span>` : "");
        const abNode = sf.ability
          ? (traitByLabel.has(sf.ability)
              ? `<button type="button" class="link-btn" data-open-kind="trait" data-open-key="${esc(sf.ability)}">${esc(sf.ability)}</button>`
              : `<span class="pill pill-neutral">${esc(sf.ability)}</span>`)
          : `<span class="muted">沿用原特性</span>`;
        const multParts = [];
        if (sf.phyMult && sf.phyMult !== 1) multParts.push(`物攻×${sf.phyMult.toFixed(2)}`);
        if (sf.spAMult && sf.spAMult !== 1) multParts.push(`特攻×${sf.spAMult.toFixed(2)}`);
        if (sf.defMult && sf.defMult !== 1) multParts.push(`防御×${sf.defMult.toFixed(2)}`);
        if (sf.scaleMult && sf.scaleMult !== 1) multParts.push(`体型×${sf.scaleMult.toFixed(2)}`);
        const multText = multParts.length ? multParts.join(" · ") : "沿用基础数值 / 机制协同";
        const movesHtml = (sf.moves || []).map((dn) => {
          const mv = moveByDef.get(dn) || moveByShort.get(dn.replace(/^PKC_Ab_/, ""));
          if (mv) {
            return `<button type="button" class="link-btn" data-open-kind="move" data-open-key="${esc(mv.shortId)}">${typeBadge(sf.dynamicMoveType || mv.type)} ${esc(mv.label)}</button>`;
          }
          return `<span class="pill pill-neutral">${esc(dn)}</span>`;
        }).join(" ");
        const dynBadge = sf.dynamicMoveType
          ? `<span class="pill pill-blue">招牌技属性同步：${esc(sf.dynamicMoveType)}系</span>`
          : "";
        const sfBaseTex = sf.tex || "";
        const sfShinyTex = sf.shinyTex || "";
        const sfImgId = (sf.portrait && sfBaseTex) ? `sfDirSprite_${sfIdx}` : "";
        const sfShinyImgId = sfShinyTex ? `sfDirShiny_${sfIdx}` : "";
        const sfAnimThumb = (sSheet, lbl) => sSheet
          ? `<span class="form-thumb checker-bg" title="点击放大查看 512×1024 四态动作图集：${esc(lbl)}"><img class="pixel-img" data-allow-zoom="1" src="${esc(sSheet)}" alt="${esc(sf.label)} ${esc(lbl)}" loading="lazy" /><span class="form-system-icon">🎞</span></span>`
          : "";
        const sfLiveAnim = sf.animSheet
          ? `<span class="form-thumb checker-bg" title="${esc(sf.label)} 实时行走/悬浮循环预览"><span class="anim-stage anim-4f" style="width:48px;height:48px;background-image:url('${esc(sf.animSheet)}');--anim-row-y:0%;"></span></span>`
          : "";
        const formSpriteThumb = sfImgId
          ? `<span class="form-thumb" title="${esc(sf.label)}（四向高清精灵）"><img id="${sfImgId}" class="pixel-img" src="${esc(spriteUrl(sfBaseTex, "south"))}" data-tex="${esc(sfBaseTex)}" alt="${esc(sf.label)} 精灵" loading="lazy" /></span>`
          : "";
        const formShinyThumb = sfShinyImgId
          ? `<span class="form-thumb form-thumb-shiny" title="${esc(sf.label)}（★ 闪光立绘）"><img id="${sfShinyImgId}" class="pixel-img" src="${esc(spriteUrl(sfShinyTex, "south"))}" data-tex="${esc(sfShinyTex)}" alt="${esc(sf.label)} 闪光" loading="lazy" /><span class="form-system-icon">★</span></span>`
          : "";
        const formDirSwitcher = sfImgId
          ? `<div class="dir-switcher" style="margin:0;justify-content:flex-start;">
              <button type="button" class="dir-btn active" data-dir="south" data-dir-target="${sfImgId}" data-dir-pair-target="${sfShinyImgId}">南(正)</button>
              <button type="button" class="dir-btn" data-dir="east" data-dir-target="${sfImgId}" data-dir-pair-target="${sfShinyImgId}">东(右)</button>
              <button type="button" class="dir-btn" data-dir="north" data-dir-target="${sfImgId}" data-dir-pair-target="${sfShinyImgId}">北(背)</button>
              <button type="button" class="dir-btn" data-dir="west" data-dir-target="${sfImgId}" data-dir-pair-target="${sfShinyImgId}">西(左)</button>
            </div>`
          : "";
        return `
          <div style="border:1px solid var(--border-subtle);background:#FFFFFF;border-radius:8px;padding:10px 12px;display:flex;flex-direction:column;gap:6px;">
            <div style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:8px;">
              <div style="display:flex;align-items:center;gap:8px;min-width:0;flex-wrap:wrap;">
                ${renderFormThumb(s.speciesKey, sf)}
                ${formSpriteThumb}
                ${formShinyThumb}
                ${sfLiveAnim}
                ${sfAnimThumb(sf.animSheet, "普色四态图集")}
                ${sfAnimThumb(sf.animSheetShiny, "闪光四态图集")}
                <div style="display:flex;flex-wrap:wrap;align-items:center;gap:6px;">
                  <strong style="font-size:13.5px;">${esc(sf.label)}</strong>
                  <span class="pill pill-blue" style="font-size:11px;">${esc(sf.category || "特殊形态")}</span>
                </div>
              </div>
              <div style="display:flex;flex-wrap:wrap;gap:4px;">${tBadges}</div>
            </div>
            ${formDirSwitcher}
            <div style="font-size:12.5px;display:flex;flex-wrap:wrap;gap:10px;align-items:center;">
              <span><strong>形态特性：</strong>${abNode}</span>
              <span><strong>数值倍率：</strong><span class="mono">${esc(multText)}</span></span>
            </div>
            ${(movesHtml || dynBadge) ? `
            <div style="font-size:12.5px;display:flex;flex-wrap:wrap;gap:6px;align-items:center;">
              <strong>形态招牌技：</strong>${movesHtml || '<span class="muted">随原技能表</span>'} ${dynBadge}
            </div>` : ""}
            <div style="font-size:12px;color:var(--ink-secondary);background:var(--bg-muted);padding:6px 8px;border-radius:6px;">
              <strong>触发与获取方式：</strong>${linkify(sf.trigger || "")}
            </div>
          </div>
        `;
      }).join("");

      return `
      <div class="feature-card" style="background:#F5FAFF;border-color:#B6D7FF;">
        <h4 style="display:flex;align-items:center;justify-content:space-between;gap:8px;">
          <span>🔮 专属形态 / Mega / 超极巨 / 觉醒 / 合体 / 动态变形详情（共 ${specialForms.length} 种）</span>
          <span class="mono muted" style="font-size:11.5px;">与游戏实装同步</span>
        </h4>
        <div style="display:flex;flex-direction:column;gap:8px;margin-top:8px;">
          ${cardsHtml}
        </div>
      </div>`;
    };
    const obtainTags = [];
    if (s.biomes && s.biomes.length) {
      const biomeNames = s.biomes.slice(0, 3).map((b) => String(b).split(",")[0]).join("、");
      obtainTags.push(`野外：${biomeNames}${s.biomes.length > 3 ? " 等" : ""}`);
    }
    obtainTags.push(s.ecology.path);
    if (s.stage === 1 && !s.isLeg && !s.isRare) obtainTags.push("培育：同种 / 同属性 / 百变怪配对生蛋");
    if (s.preEvos && s.preEvos.length) obtainTags.push("进化：由前置形态进化获得");
    if ((s.lvEvos && s.lvEvos.length) || (s.stoneEvos && s.stoneEvos.length)) obtainTags.push("可进一步进化为后续形态");

    const preHtml = s.preEvos.map((pe) => {
      const via = pe.stone ? `（${resolveThingMeta(pe.stone).label}）` : `（${pe.cond}）`;
      return `${renderSlotChip(pe.from)} <span class="muted" style="font-size:12px;">${esc(via)}</span>`;
    }).join(" ");
    const nextEvos = [
      ...s.lvEvos.map((e) => `<span style="display:inline-flex;align-items:center;gap:6px;"><span class="muted">➜ ${esc(e.cond)}：</span>${renderSlotChip(e.target)}</span>`),
      ...s.stoneEvos.map((e) => `<span style="display:inline-flex;align-items:center;gap:6px;"><span class="muted">➜</span>${renderSlotChip(e.stone)} <span class="muted">→</span> ${renderSlotChip(e.target)}</span>`)
    ].join(" ");

    const abHtml = s.abilities.map((ab, idx) => {
      const tr = traitByLabel.get(ab);
      const tag = idx === 2 ? " (隐藏)" : "";
      return tr
        ? `<button type="button" class="link-btn" data-open-kind="trait" data-open-key="${esc(ab)}">${esc(ab + tag)}</button>`
        : `<span class="pill pill-neutral">${esc(ab + tag)}</span>`;
    }).join(" ");

    const lvRows = s.lvMoves.map(([lv, sh]) => {
      const mv = moveByShort.get(sh);
      return `<tr class="${mv ? "clickable" : ""}" ${mv ? `data-open-kind="move" data-open-key="${esc(sh)}"` : ""}>
        <td class="mono">Lv.${lv}</td>
        <td><strong>${esc(mv ? mv.label : sh)}</strong></td>
        <td>${mv ? typeBadge(mv.type) : "-"}</td>
        <td class="mono">${mv ? `${mv.officialPower || "-"}` : "-"}</td>
        <td>${esc(mv ? mv.desc : "")}</td>
      </tr>`;
    }).join("");

    const tmChips = s.tmMoves.map((sh) => {
      const mv = moveByShort.get(sh);
      if (!mv) return `<span class="pill pill-neutral">${esc(sh)}</span>`;
      return `<button type="button" class="link-btn" data-open-kind="move" data-open-key="${esc(sh)}">${typeBadge(mv.type)} ${esc(mv.label)}</button>`;
    }).join(" ");

    const detailTex = resolveSpeciesDetailTex(s);
    const heroVariants = collectSpeciesSpriteVariants(s).filter((it) => !!it.tex);
    const activeHeroIdx = Math.max(0, heroVariants.findIndex((it) => it.tex === detailTex));
    const heroVarHtml = heroVariants.length > 1
      ? `<div class="variant-tabs" data-hero-variants="1">
          ${heroVariants.map((it, idx) => `<button type="button" class="variant-tab ${idx === activeHeroIdx ? "active" : ""}" data-hero-tex="${esc(it.tex)}" title="${esc(it.label)}">${esc(it.shortLabel)}</button>`).join("")}
        </div>`
      : "";
    return `
      <div class="detail-hero">
        <div class="detail-sprite-box">
          <img id="detailDirSprite" class="pixel-img" src="${esc(spriteUrl(detailTex, "south"))}" alt="${esc(s.label)}" data-tex="${esc(detailTex)}" data-cur-dir="south" />
          <div class="dir-switcher">
            <button type="button" class="dir-btn active" data-dir="south">南(正)</button>
            <button type="button" class="dir-btn" data-dir="east">东(右)</button>
            <button type="button" class="dir-btn" data-dir="north">北(背)</button>
            <button type="button" class="dir-btn" data-dir="west">西(左)</button>
          </div>
          ${heroVarHtml}
          <div style="margin-top:8px;font-size:11.5px;" class="muted">第 ${s.gen} 世代 · 阶段 ${s.stage} · 初始 Lv.${s.baseLv}</div>
        </div>
        <div>
          <div style="display:flex;flex-wrap:wrap;gap:6px;align-items:center;margin-bottom:8px;">
            ${typeBadge(s.t1)} ${s.t2 ? typeBadge(s.t2) : ""}
            ${variantBadges(s)}
            <span class="pill pill-blue">专精：${esc(s.work || "综合")}</span>
            <span class="pill pill-neutral">捕获率系数：${s.catchRate}</span>
            ${s.isLeg ? '<span class="pill pill-red">⭐ 传说/幻兽</span>' : ""}
            ${s.isRare ? '<span class="pill pill-red">✦ 异兽/悖谬</span>' : ""}
          </div>
          <p style="margin:0 0 10px;color:var(--ink-secondary);">${linkify(s.desc)}</p>
          <div style="margin-bottom:10px;display:flex;flex-wrap:wrap;gap:6px;align-items:center;">
            <strong style="font-size:12.5px;">可用特性：</strong>${abHtml}
          </div>
          <div class="stat-bars">
            ${s.stats.map((val, idx) => `
              <div class="stat-row">
                <span>${statNames[idx]}</span>
                <strong class="mono">${val}</strong>
                <div class="stat-track"><div class="stat-fill" style="width:${Math.min(100, Math.round((val / 180) * 100))}%;background:${statColors[idx]};"></div></div>
              </div>
            `).join("")}
            <div style="font-size:12px;margin-top:4px;">种族值总和（BST）：<strong class="mono">${s.bst}</strong> · 击败努力值贡献(EV)：<span class="mono">${s.ev.join("/")}</span></div>
          </div>
        </div>
      </div>

      ${renderSpriteVariants(s)}

      ${renderAnimSheetPanel(s)}

      ${exclZ ? `
      <div class="feature-card" style="background:#FFF8F6;border-color:#F6C8C9;">
        <h4>⚡ 专属 Z 招式</h4>
        <p><strong>【${esc(exclZ.name)}】</strong>（${esc(exclZ.type)}系 · ${esc(exclZ.desc)}）</p>
      </div>` : ""}

      ${renderSpecialFormsSection()}

      <div class="feature-card">
        <h4>🎯 获取方式</h4>
        <div style="display:flex;flex-wrap:wrap;gap:6px;">
          ${obtainTags.length ? obtainTags.map((t) => `<span class="pill pill-blue">${esc(t)}</span>`).join("") : '<span class="muted">该物种暂无独立野外/化石获取记录，可通过事件或特殊途径获得。</span>'}
        </div>
      </div>

      <div class="feature-card">
        <h4>🔄 进化路径</h4>
        ${(!preHtml && !nextEvos) ? '<p class="muted">该宝可梦无前置或后续进化分支。</p>' : `
          <div style="display:flex;flex-wrap:wrap;gap:8px;align-items:center;">
            ${preHtml ? `<span class="muted">前身：</span>${preHtml}<span class="muted">➜</span>` : ""}
            <strong>${esc(s.label)}</strong>
            ${nextEvos}
          </div>
        `}
      </div>

      <div class="feature-card">
        <h4>🛡️ 属性弱点与抗性（${esc(s.t1)}${s.t2 ? "/" + esc(s.t2) : ""}）</h4>
        <div style="display:flex;flex-direction:column;gap:6px;font-size:12.5px;">
          ${defProf[4].length ? `<div><strong style="color:#B42318;">4× 极弱：</strong>${defProf[4].map(typeBadge).join(" ")}</div>` : ""}
          ${defProf[2].length ? `<div><strong style="color:#D92D20;">2× 弱点：</strong>${defProf[2].map(typeBadge).join(" ")}</div>` : ""}
          ${defProf[0.5].length ? `<div><strong style="color:#166534;">0.5× 抗性：</strong>${defProf[0.5].map(typeBadge).join(" ")}</div>` : ""}
          ${defProf[0.25].length ? `<div><strong style="color:#115E59;">0.25× 双抗：</strong>${defProf[0.25].map(typeBadge).join(" ")}</div>` : ""}
          ${defProf[0].length ? `<div><strong style="color:#344054;">0× 免疫：</strong>${defProf[0].map(typeBadge).join(" ")}</div>` : ""}
        </div>
      </div>

      <div class="feature-card" data-species-ecology>
        <h4>生态与获取</h4>
        <p><strong>${esc(s.ecology.label)}</strong>${s.ecology.category === "Fossil" ? "" : ` · 调查阶级 ${s.ecology.tier}`}</p>
        <p>${esc(s.ecology.path)}</p>
        ${s.ecology.fossilItems?.length ? `<p>可用化石 ${s.ecology.fossilItems.map(id => esc(resolveThingMeta(id).label)).join("、")}</p>` : ""}
        ${s.ecology.template === "Evolution" || (s.ecology.category === "Fossil" && s.preEvos.length) ? `<p>前置物种 ${preHtml}</p>` : ""}
        ${s.ecology.tags.length ? `<div style="display:flex;flex-wrap:wrap;gap:6px;">
          ${s.ecology.tags.map(tag => `<span class="pill pill-blue">${esc(tag)}</span>`).join("")}
        </div>` : ""}
        ${s.ecology.regions.length ? `<p>自然群系与刷新权重</p>
        <div style="display:flex;flex-wrap:wrap;gap:6px;">
          ${s.ecology.regions.map(([b, w]) => `<span class="pill pill-neutral">${esc(b)} <span class="mono">(${w})</span></span>`).join("")}
        </div>` : ""}
      </div>

      <div>
        <h4 style="margin:0 0 8px;">⚡ 等级自然领悟招式（共 ${s.lvMoves.length} 项，进化完整继承）</h4>
        <div class="wiki-table-wrap"><table class="wiki-table">
          <thead><tr><th>等级</th><th>招式</th><th>属性</th><th>威力</th><th>效果简介</th></tr></thead>
          <tbody>${lvRows || '<tr><td colspan="5" class="muted">无等级招式数据</td></tr>'}</tbody>
        </table></div>
      </div>

      ${s.tmMoves.length ? `
      <details>
        <summary style="cursor:pointer;font-weight:700;padding:8px 12px;background:var(--bg-muted);border:1px solid var(--border-subtle);border-radius:6px;">
          📀 招式学习器（TM）可习得池（展开全部 ${s.tmMoves.length} 项）
        </summary>
        <div style="display:flex;flex-wrap:wrap;gap:6px;margin-top:10px;">${tmChips}</div>
      </details>` : ""}
    `;
  }

  const BUILDING_VISUAL_ZH = {
    generator: "发电功率实时脉冲灯",
    battery: "蓄电能量刻度灯",
    sawmill: "加工台运行状态灯",
    medbed: "病床体征呼吸指示灯",
    greenhouse: "植物生态补光光效",
    cooler: "冷链冻霜指示光",
    pc: "终端屏幕唤醒背光",
    healing: "治疗指示灯与旋转全息球",
    daycare: "培育屋照料指示光",
    fossil: "古生物扫描仪指示灯",
    raidden: "太晶巢穴脉动光柱",
    altar: "祭坛符文光效",
    weather: "气象调谐仪天象指示灯",
    incubator: "孵蛋能量线圈光效"
  };

  const BODY_TYPE_ZH = {
    Male: "男 (Male)",
    Female: "女 (Female)",
    Thin: "瘦 (Thin)",
    Hulk: "壮 (Hulk)",
    Fat: "胖 (Fat)",
    Child: "童 (Child)"
  };

  function renderThingDetail(kind, obj) {
    const madeBy = recipesByProduct.get(obj.defName) || [];
    const usedIn = recipesByIngredient.get(obj.defName) || [];
    const resList = (obj.research || []).map((rd) => {
      const rs = researchByDef.get(rd);
      return rs ? `<button type="button" class="link-btn" data-open-kind="research" data-open-key="${esc(rs.defName)}">🔬 ${esc(rs.label)}</button>` : "";
    }).join(" ");

    const costHtml = (obj.costList || []).length > 0
      ? `<div><h4 style="margin:0 0 8px;">🧱 建造 / 铺设消耗材料</h4><div style="display:flex;flex-wrap:wrap;gap:6px;">${obj.costList.map(([d, c]) => renderSlotChip(d, c)).join("")}</div></div>`
      : "";

    const statRows = [];
    if (obj.subCat) statRows.push(`<span class="pill pill-blue">${esc(obj.subCat)}</span>`);
    if (obj.value) statRows.push(`<span class="pill pill-neutral">市场价值 ${obj.value} 白银</span>`);
    if (obj.extra?.ballMult) statRows.push(`<span class="pill pill-red">捕获倍率 ×${obj.extra.ballMult}${obj.extra.guaranteed ? "（100% 必中）" : ""}</span>`);
    if (obj.size) statRows.push(`<span class="pill pill-neutral">占地尺寸 ${esc(obj.size)}</span>`);
    if (obj.hp) statRows.push(`<span class="pill pill-neutral">耐久度 ${obj.hp} HP</span>`);
    if (obj.growDays) statRows.push(`<span class="pill pill-green">成熟周期 ${obj.growDays} 天 · 每次收获 ${obj.harvestYield}</span> <span class="pill pill-blue">树果图 256×256</span>`);
    if (obj.harvestDef) statRows.push(`<span>产物：${renderSlotChip(obj.harvestDef)}</span>`);
    if (obj.beauty !== undefined) statRows.push(`<span class="pill pill-neutral">美观 ${obj.beauty} · 洁净 ${obj.clean}</span>`);
    if (kind === "building" && obj.multiDir) statRows.push(`<span class="pill pill-green">🧭 四方向图 (Graphic_Multi)</span>`);
    if (kind === "building" && obj.visualKind) statRows.push(`<span class="pill pill-gold">✨ 动态光效：${esc(BUILDING_VISUAL_ZH[obj.visualKind] || obj.visualKind)}</span>`);

    const headPreviewHtml = (kind === "building" && obj.multiDir && obj.tex)
      ? `<div class="thing-preview-box">
          <img id="thingDirSprite" src="${esc(spriteUrl(obj.tex, "south"))}" alt="${esc(obj.label)}" data-tex="${esc(obj.tex)}" />
          <div class="dir-switcher">
            <button type="button" class="dir-btn active" data-dir="south" data-dir-target="thingDirSprite">南</button>
            <button type="button" class="dir-btn" data-dir="east" data-dir-target="thingDirSprite">东</button>
            <button type="button" class="dir-btn" data-dir="north" data-dir-target="thingDirSprite">北</button>
            <button type="button" class="dir-btn" data-dir="west" data-dir-target="thingDirSprite">西</button>
          </div>
        </div>`
      : `<div class="entry-icon" style="width:76px;height:76px;">${imgWithFallback(obj.icon, obj.label, "", obj.label.slice(0, 2))}</div>`;

    let wornHtml = "";
    if (kind === "item" && obj.worn && obj.worn.path) {
      const bodies = obj.worn.bodies || [];
      const initBody = bodies[0] || "";
      const initUrl = wornSpriteUrl(obj.worn.path, initBody, "south");
      const bodyBtns = bodies.length > 0
        ? `<div style="display:flex;flex-wrap:wrap;gap:4px;margin-bottom:6px;">
            ${bodies.map((b, idx) => `<button type="button" class="dir-btn ${idx === 0 ? "active" : ""}" data-worn-body="${esc(b)}">${esc(BODY_TYPE_ZH[b] || b)}</button>`).join("")}
          </div>`
        : "";
      wornHtml = `
        <div class="feature-card" style="background:#F7FBF8;border-color:#BFE6CB;">
          <h4>👕 殖民者真实穿戴贴图预览${bodies.length > 0 ? `（支持 ${bodies.length} 种体型 × 4 朝向）` : "（四方向穿戴贴图）"}</h4>
          <div style="display:flex;gap:14px;align-items:center;flex-wrap:wrap;">
            <div class="thing-preview-box" style="width:112px;background:#FFF;">
              <img id="wornPreviewImg" src="${esc(initUrl)}" alt="${esc(obj.label)} 穿戴图" data-worn-path="${esc(obj.worn.path)}" data-worn-cur-body="${esc(initBody)}" data-worn-cur-dir="south" />
            </div>
            <div style="flex:1;min-width:220px;">
              ${bodyBtns}
              <div class="dir-switcher" style="justify-content:flex-start;">
                <button type="button" class="dir-btn active" data-worn-dir="south">南(正)</button>
                <button type="button" class="dir-btn" data-worn-dir="east">东(右)</button>
                <button type="button" class="dir-btn" data-worn-dir="north">北(背)</button>
                <button type="button" class="dir-btn" data-worn-dir="west">西(左)</button>
              </div>
              <div class="mono muted" style="font-size:11px;margin-top:6px;">wornGraphicPath: ${esc(obj.worn.path)}</div>
            </div>
          </div>
        </div>`;
    }

    let plantStagesHtml = "";
    if (kind === "plant" && (obj.immatureIcon || obj.leaflessIcon)) {
      const pCards = [
        { label: "成熟结果期", src: obj.icon, note: "Mature" },
        obj.immatureIcon ? { label: "未成熟幼苗期", src: obj.immatureIcon, note: "Immature" } : null,
        obj.leaflessIcon ? { label: "越冬 / 干枯落叶态", src: obj.leaflessIcon, note: "Leafless" } : null
      ].filter(Boolean);
      plantStagesHtml = `
        <div class="feature-card" style="background:#F7FBF8;border-color:#BFE6CB;">
          <h4>🌱 植物全生长阶段贴图（${pCards.length} 态）</h4>
          <div class="feature-grid">
            ${pCards.map((pc) => `
              <div class="feature-card" style="background:#FFF;text-align:center;">
                <div class="checker-bg" style="height:132px;padding:6px;display:flex;align-items:center;justify-content:center;border:1px solid var(--border-subtle);border-radius:6px;margin-bottom:6px;">
                  ${imgWithFallback(pc.src, `${obj.label} ${pc.label}`, "pixel-img variant-img", pc.note)}
                </div>
                <strong style="font-size:12.5px;">${esc(pc.label)}</strong>
                <div class="mono muted" style="font-size:11px;">${esc(pc.note)}</div>
              </div>
            `).join("")}
          </div>
        </div>`;
    }

    return `
      <div style="display:flex;gap:16px;align-items:flex-start;flex-wrap:wrap;">
        ${headPreviewHtml}
        <div style="flex:1;min-width:220px;">
          <div style="display:flex;flex-wrap:wrap;gap:6px;margin-bottom:8px;">${statRows.join("")} ${resList}</div>
          <p style="margin:0;color:var(--ink-secondary);">${linkify(obj.desc)}</p>
        </div>
      </div>
      ${plantStagesHtml}
      ${wornHtml}
      ${costHtml}
      <div>
        <h4 style="margin:0 0 8px;">🛠️ 获取方式：合成此词条的配方（${madeBy.length}）</h4>
        ${madeBy.length ? `<div class="recipe-grid">${madeBy.map(renderRecipeCard).join("")}</div>` : '<p class="muted" style="margin:0;">非工坊直接合成产物（可通过商人购买、种植收获、探索或活动获取）。</p>'}
      </div>
      <div>
        <h4 style="margin:0 0 8px;">🔗 用途索引：作为原料参与以下配方（${usedIn.length}）</h4>
        ${usedIn.length ? `<div class="recipe-grid">${usedIn.map(renderRecipeCard).join("")}</div>` : '<p class="muted" style="margin:0;">当前无以此词条作为直接原料的工作台配方。</p>'}
      </div>
    `;
  }

  function renderMoveDetail(m) {
    const learners = moveLearnersMap.get(m.shortId) || [];
    const preview = learners.slice(0, 48).map(({ sp, how }) => `
      <button type="button" class="party-mon" data-open-kind="species" data-open-key="${esc(sp.defName)}">
        ${imgWithFallback(spriteUrl(sp.tex, "south"), sp.label, "pixel-img", "")}
        <span>${esc(sp.label)}</span>
        <span class="mono muted">${esc(how)}</span>
      </button>
    `).join("");

    return `
      <div style="display:flex;gap:14px;align-items:flex-start;">
        <div class="entry-icon" style="width:64px;height:64px;">${imgWithFallback(m.icon, m.label, "", m.type.slice(0, 1))}</div>
        <div>
          <div style="display:flex;flex-wrap:wrap;gap:6px;margin-bottom:8px;">
            ${typeBadge(m.type)}
            <span class="pill pill-blue">${esc(m.cat)} / ${esc(m.kind)}</span>
            <span class="pill pill-neutral">正作威力 ${m.officialPower || "-"} · RimWorld威力 ${m.power || "-"}</span>
            <span class="pill pill-neutral">冷却 ${m.cd} ticks · 命中 ${m.acc === 0 ? "必中" : `${m.acc}%`}</span>
            ${m.aoe ? `<span class="pill pill-red">AOE 半径 ${m.aoe}</span>` : ""}
            ${m.hediff ? `<button type="button" class="link-btn" data-open-kind="hediff" data-open-key="${esc(m.hediff)}">状态：${esc(hediffByDef.get(m.hediff)?.label || m.hediff)}</button>` : ""}
          </div>
          <p style="margin:0;color:var(--ink-secondary);">${linkify(m.desc)}</p>
        </div>
      </div>
      <div>
        <h4 style="margin:0 0 8px;">📚 可习得该招式的宝可梦（共 ${learners.length} 种，展示前 ${Math.min(48, learners.length)} 项）</h4>
        <div class="stage-party">${preview || '<span class="muted">暂无物种默认习得记录</span>'}</div>
      </div>
    `;
  }

  function renderTraitDetail(t) {
    const holdersHtml = t.holders.slice(0, 60).map((d) => {
      const sp = speciesByDef.get(d);
      if (!sp) return "";
      return `<button type="button" class="party-mon" data-open-kind="species" data-open-key="${esc(sp.defName)}">
        ${imgWithFallback(spriteUrl(sp.tex, "south"), sp.label, "pixel-img", "")}
        <span>${esc(sp.label)}</span>
      </button>`;
    }).join("");

    return `
      <div class="feature-card" style="background:#FFF;">
        <h4>特性机制说明</h4>
        <p>${linkify(t.desc)}</p>
      </div>
      <div>
        <h4 style="margin:0 0 8px;">🧬 持有此特性的宝可梦（共 ${t.holders.length} 种）</h4>
        <div class="stage-party">${holdersHtml || '<span class="muted">暂无图鉴默认持有记录</span>'}</div>
      </div>
    `;
  }

  function renderResearchDetail(r) {
    const preChips = r.prereqs.map((p) => {
      const pr = researchByDef.get(p);
      return pr ? `<button type="button" class="link-btn" data-open-kind="research" data-open-key="${esc(pr.defName)}">🔬 ${esc(pr.label)}</button>` : "";
    }).join(" ");
    const unlockChips = [
      ...r.unlocksBuildings.map((d) => renderSlotChip(d)),
      ...r.unlocksPlants.map((d) => renderSlotChip(d)),
      ...r.unlocksTerrains.map((d) => renderSlotChip(d)),
      ...r.unlocksRecipes.map((rd) => {
        const rc = recipeByDef.get(rd);
        return rc ? `<button type="button" class="link-btn" data-open-kind="recipe" data-open-key="${esc(rc.defName)}">🧪 ${esc(rc.label)}</button>` : "";
      })
    ].join(" ");
    return `
      <div class="feature-card" style="background:#FFF;">
        <div style="display:flex;gap:8px;margin-bottom:8px;flex-wrap:wrap;">
          <span class="pill pill-blue">${esc(r.techLevel)}</span>
          <span class="pill pill-red">研发消耗 ${r.cost} 点</span>
          ${preChips ? `<span class="muted">前置：</span>${preChips}` : '<span class="pill pill-green">科技起点</span>'}
        </div>
        <p>${linkify(r.desc)}</p>
      </div>
      <div>
        <h4 style="margin:0 0 8px;">🔓 解锁的全部设施与制作配方</h4>
        <div style="display:flex;flex-wrap:wrap;gap:6px;">${unlockChips || '<span class="muted">无额外独立词条</span>'}</div>
      </div>
    `;
  }

  // ==================== 全局搜索 (Ctrl+K) ====================
  function performGlobalSearch(raw) {
    const dd = document.getElementById("globalSearchDropdown");
    const q = raw.trim().toLowerCase();
    if (!q) {
      dd.classList.add("hidden");
      return;
    }

    const groups = [
      {
        title: "宝可梦物种",
        rows: D.species.filter((s) => `${s.id} ${s.label} ${s.defName} ${s.speciesKey} ${speciesAliasText(s)}`.toLowerCase().includes(q)).slice(0, 6)
          .map((s) => ({ kind: "species", key: s.defName, label: `#${s.id} ${s.label}`, sub: s.defName, img: spriteUrl(s.tex, "south"), pixel: true }))
      },
      {
        title: "物品 / 建筑 / 植物 / 地形",
        rows: [
          ...D.items.filter((x) => `${x.label} ${x.defName}`.toLowerCase().includes(q)).map((x) => ({ kind: "item", key: x.defName, label: x.label, sub: x.defName, img: x.icon })),
          ...D.buildings.filter((x) => `${x.label} ${x.defName}`.toLowerCase().includes(q)).map((x) => ({ kind: "building", key: x.defName, label: x.label, sub: x.defName, img: x.icon })),
          ...D.plants.filter((x) => `${x.label} ${x.defName}`.toLowerCase().includes(q)).map((x) => ({ kind: "plant", key: x.defName, label: x.label, sub: x.defName, img: x.icon })),
          ...D.terrains.filter((x) => `${x.label} ${x.defName}`.toLowerCase().includes(q)).map((x) => ({ kind: "terrain", key: x.defName, label: x.label, sub: x.defName, img: x.icon }))
        ].slice(0, 6)
      },
      {
        title: "原生招式与正作特性",
        rows: [
          ...D.moves.filter((m) => `${m.label} ${m.defName}`.toLowerCase().includes(q)).slice(0, 4).map((m) => ({ kind: "move", key: m.shortId, label: m.label, sub: m.type, img: m.icon })),
          ...D.traits.filter((t) => `${t.label} ${t.defName}`.toLowerCase().includes(q)).slice(0, 3).map((t) => ({ kind: "trait", key: t.label, label: `特性：${t.label}`, sub: `${t.holders.length}种`, img: "" }))
        ]
      },
      {
        title: "配方、研究与状态",
        rows: [
          ...D.recipes.filter((r) => `${r.label} ${r.defName}`.toLowerCase().includes(q)).slice(0, 3).map((r) => ({ kind: "recipe", key: r.defName, label: `配方：${r.label}`, sub: r.defName, img: "" })),
          ...D.research.filter((r) => `${r.label} ${r.defName}`.toLowerCase().includes(q)).slice(0, 3).map((r) => ({ kind: "research", key: r.defName, label: `科技：${r.label}`, sub: `${r.cost}pt`, img: "" })),
          ...D.hediffs.filter((h) => `${h.label} ${h.defName}`.toLowerCase().includes(q)).slice(0, 3).map((h) => ({ kind: "hediff", key: h.defName, label: `状态：${h.label}`, sub: h.defName, img: "" }))
        ]
      },
      {
        title: "技能、属性与联动",
        rows: [
          ...D.mechanics.systemGuide.rimTraits.filter((t) => `${t.name} ${t.desc}`.toLowerCase().includes(q)).slice(0, 4).map((t) => ({ kind: "tab", key: "systems", label: `词条：${t.name}`, sub: t.type, img: "" })),
          ...D.mechanics.systemGuide.integration.filter((t) => `${t.title} ${t.desc}`.toLowerCase().includes(q)).slice(0, 4).map((t) => ({ kind: "tab", key: "systems", label: `${t.icon} ${t.title}`, sub: "环世界联动", img: "" }))
        ]
      },
      {
        title: "获取方式与特殊事件",
        rows: [
          ...D.mechanics.acquisition.methods.filter((m) => `${m.name} ${m.tag} ${m.desc}`.toLowerCase().includes(q)).slice(0, 4).map((m) => ({ kind: "tab", key: "obtain", label: `${m.icon} ${m.name}`, sub: m.tag, img: "" })),
          ...D.incidents.filter((i) => `${i.label} ${i.defName} ${i.effect || ""}`.toLowerCase().includes(q)).slice(0, 4).map((i) => ({ kind: "tab", key: "events", label: `${i.icon || "🎲"} ${i.label}`, sub: i.tag || i.defName, img: "" }))
        ]
      }
    ].filter((g) => g.rows.length > 0);

    if (groups.length === 0) {
      dd.innerHTML = `<div style="padding:12px;" class="muted">未检索到与“${esc(raw)}”相关的词条。</div>`;
    } else {
      dd.innerHTML = groups.map((g) => `
        <div class="search-group-title">${esc(g.title)}</div>
        ${g.rows.map((r) => `
          <button type="button" class="search-item" data-open-kind="${esc(r.kind)}" data-open-key="${esc(r.key)}">
            ${r.img ? imgWithFallback(r.img, r.label, r.pixel ? "pixel-img" : "", "") : "<span>📄</span>"}
            <span>${esc(r.label)}</span>
            <span class="search-item-meta">${esc(r.sub)}</span>
          </button>
        `).join("")}
      `).join("");
    }
    dd.classList.remove("hidden");
  }

  function showToast(msg) {
    const box = document.getElementById("toastBox");
    box.textContent = msg;
    box.classList.remove("hidden");
    clearTimeout(showToast._timer);
    showToast._timer = setTimeout(() => box.classList.add("hidden"), 2000);
  }

  // ==================== 统一事件委派与 Hash 路由 ====================
  function switchTab(tabId, subOpt) {
    if (!TABS.some((t) => t.id === tabId)) return;
    state.tab = tabId;
    if (tabId === "items" && subOpt) {
      state.items.sub = subOpt;
      state.items.cat = "all";
      state.items.page = 1;
    }
    if (tabId === "moves" && subOpt) {
      state.moves.sub = subOpt;
      state.moves.page = 1;
    }
    if (tabId === "recipes" && subOpt) {
      state.recipes.sub = subOpt;
      state.recipes.page = 1;
    }
    window.location.hash = tabId;
    renderTab();
    window.scrollTo({ top: 0, behavior: "instant" });
  }

  document.addEventListener("click", (e) => {
    const t = e.target;
    const dd = document.getElementById("globalSearchDropdown");
    if (!t.closest(".global-search-wrap")) {
      dd.classList.add("hidden");
    }

    const dirBtn = t.closest("[data-dir]");
    if (dirBtn) {
      const targetId = dirBtn.dataset.dirTarget || "detailDirSprite";
      const img = document.getElementById(targetId);
      if (img) {
        img.dataset.curDir = dirBtn.dataset.dir;
        img.src = spriteUrl(img.dataset.tex, dirBtn.dataset.dir);
        dirBtn.parentElement.querySelectorAll(".dir-btn").forEach((b) => b.classList.remove("active"));
        dirBtn.classList.add("active");
      }
      const pairId = dirBtn.dataset.dirPairTarget;
      if (pairId) {
        const pairImg = document.getElementById(pairId);
        if (pairImg) {
          pairImg.src = spriteUrl(pairImg.dataset.tex, dirBtn.dataset.dir);
        }
      }
      return;
    }

    const heroTexBtn = t.closest("[data-hero-tex]");
    if (heroTexBtn) {
      const img = document.getElementById("detailDirSprite");
      if (img) {
        img.dataset.tex = heroTexBtn.dataset.heroTex;
        img.src = spriteUrl(img.dataset.tex, img.dataset.curDir || "south");
        heroTexBtn.parentElement.querySelectorAll(".variant-tab").forEach((b) => b.classList.remove("active"));
        heroTexBtn.classList.add("active");
      }
      return;
    }

    const animSheetBtn = t.closest("[data-anim-sheet]");
    if (animSheetBtn) {
      const stage = document.getElementById("spAnimStage");
      if (stage) {
        stage.dataset.baseSheet = animSheetBtn.dataset.animSheet || "";
        stage.dataset.extSheet = animSheetBtn.dataset.animExtSheet || "";
        animSheetBtn.parentElement.querySelectorAll(".variant-tab").forEach((b) => b.classList.remove("active"));
        animSheetBtn.classList.add("active");
        applyAnimStageState(stage);
      }
      return;
    }

    const animActBtn = t.closest("[data-anim-action]");
    if (animActBtn) {
      const stage = document.getElementById("spAnimStage");
      if (stage) {
        const act = animActBtn.dataset.animAction;
        stage.dataset.action = act;
        animActBtn.parentElement.querySelectorAll(".dir-btn").forEach((b) => b.classList.remove("active"));
        animActBtn.classList.add("active");
        applyAnimStageState(stage);
      }
      return;
    }

    const animDirBtn = t.closest("[data-anim-dir]");
    if (animDirBtn) {
      const stage = document.getElementById("spAnimStage");
      if (stage) {
        stage.dataset.dir = animDirBtn.dataset.animDir;
        animDirBtn.parentElement.querySelectorAll(".dir-btn").forEach((b) => b.classList.remove("active"));
        animDirBtn.classList.add("active");
        applyAnimStageState(stage);
      }
      return;
    }

    const jumpGalBtn = t.closest("[data-gallery-jump]");
    if (jumpGalBtn) {
      e.preventDefault();
      if (state.modalStack.length > 0) {
        document.getElementById("entryModalBackdrop")?.classList.add("hidden");
        state.modalStack = [];
      }
      state.gallery.cat = "all";
      state.gallery.dir = "all";
      state.gallery.dirFilter = "all";
      state.gallery.vfxSet = "all";
      state.gallery.q = jumpGalBtn.dataset.galleryJump || "";
      state.gallery.page = 1;
      switchTab("gallery");
      return;
    }

    const wornBodyBtn = t.closest("[data-worn-body]");
    if (wornBodyBtn) {
      const img = document.getElementById("wornPreviewImg");
      if (img) {
        img.dataset.wornCurBody = wornBodyBtn.dataset.wornBody;
        img.src = wornSpriteUrl(img.dataset.wornPath, img.dataset.wornCurBody, img.dataset.wornCurDir);
        wornBodyBtn.parentElement.querySelectorAll(".dir-btn").forEach((b) => b.classList.remove("active"));
        wornBodyBtn.classList.add("active");
      }
      return;
    }

    const wornDirBtn = t.closest("[data-worn-dir]");
    if (wornDirBtn) {
      const img = document.getElementById("wornPreviewImg");
      if (img) {
        img.dataset.wornCurDir = wornDirBtn.dataset.wornDir;
        img.src = wornSpriteUrl(img.dataset.wornPath, img.dataset.wornCurBody, img.dataset.wornCurDir);
        wornDirBtn.parentElement.querySelectorAll(".dir-btn").forEach((b) => b.classList.remove("active"));
        wornDirBtn.classList.add("active");
      }
      return;
    }

    const openEl = t.closest("[data-open-kind]");
    if (openEl) {
      e.preventDefault();
      dd.classList.add("hidden");
      if (openEl.dataset.openKind === "tab") {
        switchTab(openEl.dataset.openKey);
        return;
      }
      openEntry(openEl.dataset.openKind, openEl.dataset.openKey, true);
      return;
    }

    const tabEl = t.closest("[data-tab]");
    if (tabEl) {
      e.preventDefault();
      if (state.modalStack.length > 0) {
        document.getElementById("entryModalBackdrop")?.classList.add("hidden");
        state.modalStack = [];
      }
      switchTab(tabEl.dataset.tab, tabEl.dataset.sub);
      const scrollId = tabEl.dataset.scrollId || (tabEl.dataset.calcScroll ? "typeCalcSection" : "");
      if (scrollId) {
        setTimeout(() => {
          document.getElementById(scrollId)?.scrollIntoView({ behavior: "instant", block: "start" });
        }, 60);
      }
      return;
    }

    // 局部筛选按钮
    if (t.closest("[data-dex-gen]")) { state.dex.gen = t.closest("[data-dex-gen]").dataset.dexGen; state.dex.page = 1; renderTab(); return; }
    if (t.closest("[data-dex-view]")) { state.dex.view = t.closest("[data-dex-view]").dataset.dexView; renderTab(); return; }
    if (t.closest("[data-dex-page]")) { state.dex.page = Number(t.closest("[data-dex-page]").dataset.dexPage); renderTab(); window.scrollTo(0, 260); return; }

    if (t.closest("[data-items-sub]")) { state.items.sub = t.closest("[data-items-sub]").dataset.itemsSub; state.items.cat = "all"; state.items.page = 1; renderTab(); return; }
    if (t.closest("[data-items-cat]")) { state.items.cat = t.closest("[data-items-cat]").dataset.itemsCat; state.items.page = 1; renderTab(); return; }
    if (t.closest("[data-items-view]")) { state.items.view = t.closest("[data-items-view]").dataset.itemsView; renderTab(); return; }
    if (t.closest("[data-items-page]")) { state.items.page = Number(t.closest("[data-items-page]").dataset.itemsPage); renderTab(); window.scrollTo(0, 260); return; }

    if (t.closest("[data-moves-sub]")) { state.moves.sub = t.closest("[data-moves-sub]").dataset.movesSub; state.moves.page = 1; renderTab(); return; }
    if (t.closest("[data-moves-page]")) { state.moves.page = Number(t.closest("[data-moves-page]").dataset.movesPage); renderTab(); window.scrollTo(0, 260); return; }

    if (t.closest("[data-recipes-sub]")) { state.recipes.sub = t.closest("[data-recipes-sub]").dataset.recipesSub; state.recipes.page = 1; renderTab(); return; }
    if (t.closest("[data-select-tech]")) { state.recipes.selectedTech = t.closest("[data-select-tech]").dataset.selectTech; renderTab(); return; }
    if (t.closest("[data-recipes-page]")) { state.recipes.page = Number(t.closest("[data-recipes-page]").dataset.recipesPage); renderTab(); window.scrollTo(0, 260); return; }

    if (t.closest("[data-league-region]")) { state.league.region = t.closest("[data-league-region]").dataset.leagueRegion; state.league.q = ""; renderTab(); return; }
    if (t.closest("[data-held-cat]")) { state.gear.cat = t.closest("[data-held-cat]").dataset.heldCat; state.gear.q = ""; renderTab(); return; }
    if (t.closest("[data-form-source]")) { state.gear.formSource = t.closest("[data-form-source]").dataset.formSource; renderTab(); return; }

    if (t.closest("[data-gallery-cat]")) { state.gallery.cat = t.closest("[data-gallery-cat]").dataset.galleryCat; state.gallery.dir = "all"; state.gallery.vfxSet = "all"; state.gallery.page = 1; renderTab(); return; }
    if (t.closest("[data-gallery-vfxset]")) { state.gallery.vfxSet = t.closest("[data-gallery-vfxset]").dataset.galleryVfxset; state.gallery.page = 1; renderTab(); return; }
    if (t.closest("[data-gallery-size]")) { state.gallery.size = t.closest("[data-gallery-size]").dataset.gallerySize; renderTab(); return; }
    if (t.closest("[data-gallery-checker]")) { state.gallery.checker = !state.gallery.checker; renderTab(); return; }
    if (t.closest("[data-gallery-reset]")) { state.gallery = { ...state.gallery, cat: "all", dir: "all", vfxSet: "all", dirFilter: "all", q: "", page: 1 }; renderTab(); return; }
    if (t.closest("[data-gallery-page]")) { state.gallery.page = Number(t.closest("[data-gallery-page]").dataset.galleryPage); renderTab(); window.scrollTo(0, 260); return; }
  });

  document.addEventListener("input", (e) => {
    const id = e.target.id;
    const val = e.target.value;
    if (id === "globalSearchInput") { performGlobalSearch(val); return; }
    if (id === "dexSearchInput") { state.dex.q = val; state.dex.page = 1; renderTab(); refocusInput(id, val); return; }
    if (id === "itemsSearchInput") { state.items.q = val; state.items.page = 1; renderTab(); refocusInput(id, val); return; }
    if (id === "movesSearchInput") { state.moves.q = val; state.moves.page = 1; renderTab(); refocusInput(id, val); return; }
    if (id === "recipesSearchInput") { state.recipes.q = val; state.recipes.page = 1; renderTab(); refocusInput(id, val); return; }
    if (id === "leagueSearchInput") { state.league.q = val; renderTab(); refocusInput(id, val); return; }
    if (id === "hediffSearchInput") { state.guide.hediffQ = val; renderTab(); refocusInput(id, val); return; }
    if (id === "heldItemSearchInput") { state.gear.q = val; renderTab(); refocusInput(id, val); return; }
    if (id === "formSearchInput") { state.gear.formQ = val; renderTab(); refocusInput(id, val); return; }
    if (id === "gallerySearchInput") { state.gallery.q = val; state.gallery.page = 1; renderTab(); refocusInput(id, val); return; }
  });

  function refocusInput(id, val) {
    const el = document.getElementById(id);
    if (el) {
      el.focus();
      el.setSelectionRange(val.length, val.length);
    }
  }

  document.addEventListener("change", (e) => {
    const id = e.target.id;
    const val = e.target.value;
    if (id === "dexTypeSelect") { state.dex.type = val; state.dex.page = 1; renderTab(); }
    else if (id === "dexWorkSelect") { state.dex.work = val; state.dex.page = 1; renderTab(); }
    else if (id === "dexRaritySelect") { state.dex.rarity = val; state.dex.page = 1; renderTab(); }
    else if (id === "dexSortSelect") { state.dex.sort = val; state.dex.page = 1; renderTab(); }
    else if (id === "movesTypeSelect") { state.moves.type = val; state.moves.page = 1; renderTab(); }
    else if (id === "movesCatSelect") { state.moves.cat = val; state.moves.page = 1; renderTab(); }
    else if (id === "movesKindSelect") { state.moves.kind = val; state.moves.page = 1; renderTab(); }
    else if (id === "recipesUserSelect") { state.recipes.user = val; state.recipes.page = 1; renderTab(); }
    else if (id === "recipesResearchSelect") { state.recipes.research = val; state.recipes.page = 1; renderTab(); }
    else if (id === "calcAtkSelect") { state.guide.atkType = val; renderTab(); }
    else if (id === "calcDef1Select") { state.guide.defType1 = val; renderTab(); }
    else if (id === "calcDef2Select") { state.guide.defType2 = val; renderTab(); }
    else if (id === "galleryDirSelect") { state.gallery.dir = val; state.gallery.vfxSet = "all"; state.gallery.page = 1; renderTab(); }
    else if (id === "galleryDirFilterSelect") { state.gallery.dirFilter = val; state.gallery.page = 1; renderTab(); }
    else if (id === "galleryPageSizeSelect") { state.gallery.pageSize = Number(val) || 120; state.gallery.page = 1; renderTab(); }
  });

  // 顶部动作 & 弹窗控制
  document.getElementById("brandHomeBtn").addEventListener("click", () => switchTab("intro"));
  document.getElementById("randomPokeBtn").addEventListener("click", () => {
    const pick = D.species[Math.floor(Math.random() * D.species.length)];
    if (pick) openEntry("species", pick.defName, true);
  });
  document.getElementById("calcQuickBtn").addEventListener("click", () => {
    switchTab("guide");
    setTimeout(() => document.getElementById("typeCalcSection")?.scrollIntoView({ behavior: "instant" }), 40);
  });

  document.getElementById("modalCloseBtn").addEventListener("click", () => {
    state.modalStack = [];
    document.getElementById("entryModalBackdrop").classList.add("hidden");
  });
  document.getElementById("entryModalBackdrop").addEventListener("click", (e) => {
    if (e.target.id === "entryModalBackdrop") {
      state.modalStack = [];
      e.target.classList.add("hidden");
    }
  });
  document.getElementById("modalBackBtn").addEventListener("click", () => {
    if (state.modalStack.length > 1) {
      state.modalStack.pop();
      const prev = state.modalStack[state.modalStack.length - 1];
      openEntry(prev.kind, prev.key, false);
    }
  });
  document.getElementById("modalCopyBtn").addEventListener("click", (e) => {
    const val = e.currentTarget.dataset.copyVal || "";
    if (!val) return;
    if (navigator.clipboard && navigator.clipboard.writeText) {
      navigator.clipboard.writeText(val).then(() => showToast(`已复制 DefName：${val}`)).catch(() => showToast(`DefName：${val}`));
    } else {
      showToast(`DefName：${val}`);
    }
  });

  // 图片点击放大预览（Lightbox，支持滚轮缩放 / 拖拽平移 / 双击切换）
  const lightbox = (() => {
    const root = document.getElementById("imageLightbox");
    if (!root) return null;
    const stage = document.getElementById("imageLightboxStage");
    const img = document.getElementById("imageLightboxImg");
    const caption = document.getElementById("imageLightboxCaption");
    const zoomLabel = document.getElementById("imageLightboxReset");
    let fitScale = 1;
    let scale = 1;
    let tx = 0;
    let ty = 0;
    let minScale = 0.05;
    let maxScale = 12;
    let naturalW = 1;
    let naturalH = 1;
    let dragging = false;
    let moved = false;
    let lastX = 0;
    let lastY = 0;
    let baseTx = 0;
    let baseTy = 0;

    const isOpen = () => !root.classList.contains("hidden");
    const clampScale = (v) => Math.max(minScale, Math.min(maxScale, v));

    function apply() {
      img.style.transform = `translate(-50%, -50%) translate(${tx}px, ${ty}px) scale(${scale})`;
      if (zoomLabel) zoomLabel.textContent = `${Math.round(scale * 100)}%`;
    }

    function computeFit() {
      const rect = stage.getBoundingClientRect();
      const availW = Math.max(1, rect.width - 64);
      const availH = Math.max(1, rect.height - 64);
      fitScale = Math.min(availW / naturalW, availH / naturalH);
      if (naturalW <= availW && naturalH <= availH) {
        fitScale = Math.min(8, Math.max(1, fitScale));
      }
      if (!isFinite(fitScale) || fitScale <= 0) fitScale = 1;
      minScale = Math.min(fitScale * 0.25, 0.25);
      maxScale = Math.max(12, fitScale * 8);
    }

    function resetView() {
      computeFit();
      scale = fitScale;
      tx = 0;
      ty = 0;
      apply();
    }

    function open(src, alt, pixelated) {
      if (!src) return;
      caption.textContent = alt || "图片预览";
      img.classList.toggle("pixelated", !!pixelated);
      img.alt = alt || "";
      img.onload = () => {
        naturalW = img.naturalWidth || 1;
        naturalH = img.naturalHeight || 1;
        resetView();
      };
      img.src = src;
      root.classList.remove("hidden");
      document.body.classList.add("lightbox-open");
      if (img.complete && img.naturalWidth) {
        naturalW = img.naturalWidth;
        naturalH = img.naturalHeight;
        resetView();
      }
    }

    function close() {
      root.classList.add("hidden");
      document.body.classList.remove("lightbox-open");
      dragging = false;
      img.onload = null;
      img.removeAttribute("src");
    }

    function zoomBy(factor) {
      scale = clampScale(scale * factor);
      apply();
    }

    stage.addEventListener("wheel", (e) => {
      if (!isOpen()) return;
      e.preventDefault();
      const next = clampScale(scale * Math.pow(1.0016, -e.deltaY));
      const rect = stage.getBoundingClientRect();
      const cx = e.clientX - rect.left - rect.width / 2;
      const cy = e.clientY - rect.top - rect.height / 2;
      const ratio = next / scale;
      tx = cx - (cx - tx) * ratio;
      ty = cy - (cy - ty) * ratio;
      scale = next;
      apply();
    }, { passive: false });

    stage.addEventListener("pointerdown", (e) => {
      if (!isOpen() || e.button !== 0) return;
      dragging = true;
      moved = false;
      lastX = e.clientX;
      lastY = e.clientY;
      baseTx = tx;
      baseTy = ty;
      try { stage.setPointerCapture(e.pointerId); } catch (_) {}
    });

    stage.addEventListener("pointermove", (e) => {
      if (!dragging) return;
      const dx = e.clientX - lastX;
      const dy = e.clientY - lastY;
      if (Math.abs(dx) + Math.abs(dy) > 2) moved = true;
      tx = baseTx + dx;
      ty = baseTy + dy;
      apply();
    });

    stage.addEventListener("pointerup", (e) => {
      if (!dragging) return;
      dragging = false;
      try { stage.releasePointerCapture(e.pointerId); } catch (_) {}
      if (!moved && e.target === stage) close();
    });

    stage.addEventListener("pointercancel", () => { dragging = false; });

    img.addEventListener("dblclick", (e) => {
      e.preventDefault();
      if (scale < fitScale * 1.8) {
        scale = clampScale(fitScale * 2.5);
        tx = 0;
        ty = 0;
      } else {
        scale = fitScale;
        tx = 0;
        ty = 0;
      }
      apply();
    });

    document.getElementById("imageLightboxClose").addEventListener("click", close);
    document.getElementById("imageZoomIn").addEventListener("click", () => zoomBy(1.35));
    document.getElementById("imageZoomOut").addEventListener("click", () => zoomBy(1 / 1.35));
    document.getElementById("imageLightboxReset").addEventListener("click", resetView);

    return { open, close, isOpen };
  })();

  document.addEventListener("click", (e) => {
    if (!lightbox) return;
    const target = e.target && e.target.closest ? e.target.closest("img") : null;
    if (!target) return;
    if (target.closest("#imageLightbox")) return;
    if (target.closest(".type-badge, .brand, .topbar, .tabs-bar, button, a, .icon-fallback")) return;
    if (target.classList.contains("type-icon") || target.classList.contains("no-zoom")) return;
    if (target.dataset.noZoom === "1") return;
    if (!target.naturalWidth || !target.naturalHeight) return;
    if ((target.naturalWidth < 64 || target.naturalHeight < 64) && target.dataset.allowZoom !== "1") return;
    e.preventDefault();
    lightbox.open(
      target.currentSrc || target.src,
      target.alt || target.title || "",
      target.classList.contains("pixel-img")
    );
  });

  document.addEventListener("keydown", (e) => {
    if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
      e.preventDefault();
      const inp = document.getElementById("globalSearchInput");
      inp.focus();
      inp.select();
    } else if (e.key === "Escape") {
      if (lightbox && lightbox.isOpen()) {
        e.preventDefault();
        lightbox.close();
        return;
      }
      document.getElementById("globalSearchDropdown").classList.add("hidden");
      state.modalStack = [];
      document.getElementById("entryModalBackdrop").classList.add("hidden");
    }
  });

  // 吸顶导航与回到顶部
  function syncStickyMetrics() {
    const topbar = document.querySelector(".topbar");
    const tabsBar = document.querySelector(".tabs-bar");
    const root = document.documentElement;
    if (topbar) root.style.setProperty("--topbar-h", topbar.offsetHeight + "px");
    if (tabsBar) root.style.setProperty("--tabs-h", tabsBar.offsetHeight + "px");
  }

  const backToTopBtn = document.getElementById("backToTopBtn");
  if (backToTopBtn) {
    backToTopBtn.addEventListener("click", () => window.scrollTo({ top: 0, behavior: "smooth" }));
    const syncBackToTop = () => backToTopBtn.classList.toggle("show", window.scrollY > 480);
    window.addEventListener("scroll", syncBackToTop, { passive: true });
    syncBackToTop();
  }
  window.addEventListener("resize", syncStickyMetrics);
  window.addEventListener("load", syncStickyMetrics);

  // 初始化与 Hash 解析
  renderSideInfobox();
  const h = (window.location.hash || "").replace(/^#/, "");
  if (h.startsWith("entry/")) {
    const parts = h.split("/");
    renderTab();
    if (parts[1] && parts[2]) openEntry(parts[1], parts[2], true);
  } else {
    if (TABS.some((t) => t.id === h)) state.tab = h;
    renderTab();
  }
  syncStickyMetrics();
})();
