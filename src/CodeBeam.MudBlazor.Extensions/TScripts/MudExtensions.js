class MudScrollManagerExtended {

    _latestScrollRequests = new Map();

    // Centers the child inside the scrollable parent. It never scrolls the document.
    // Right after the popover opens it may not be laid out yet, so it retries for a few frames.
    // A newer call for the same parent cancels the retries of the older one.
    // With instant, a scrollable parent (vertical scrollbar) jumps to the target even if CSS says scroll-behavior: smooth. Callers that don't ask for it keep the default behavior.
    // The sticky header (search and select all) covers the top of the parent, so the child is centered in the part below it.
    scrollToMiddle(parentId, childId, attempts = 10, token = null, instant = false, headerId = null) {
        if (token === null) {
            token = {};
        }
        this._latestScrollRequests.set(parentId, token);

        const parent = document.getElementById(parentId);
        const child = document.getElementById(childId);

        if (!parent || !child || !child.offsetParent) {
            if (attempts > 0) {
                requestAnimationFrame(() => {
                    if (this._latestScrollRequests.get(parentId) === token) {
                        this.scrollToMiddle(parentId, childId, attempts - 1, token, instant, headerId);
                    }
                });
            }
            else {
                this._latestScrollRequests.delete(parentId);
            }
            return;
        }

        this._latestScrollRequests.delete(parentId);

        const top = this.middleOffset(parent, child, headerId);
        const max = Math.max(0, parent.scrollHeight - parent.clientHeight);

        if (instant && max > 0) {
            parent.scrollTo({ top: top, behavior: "instant" });
        }
        else {
            parent.scrollTop = top;
        }
    }

    // The scroll offset that centers the child in the part of the parent below the sticky header, limited to the scrollable range.
    // Bounding rects are used instead of offsetTop, because the offsetParent of the child is not always the scroll container.
    // The scale compensates the transform of the opening popover animation.
    middleOffset(parent, child, headerId) {
        const parentRect = parent.getBoundingClientRect();
        const childRect = child.getBoundingClientRect();
        const scale = parent.offsetHeight > 0 && parentRect.height > 0 ? parentRect.height / parent.offsetHeight : 1;
        const childTop = (childRect.top - parentRect.top) / scale + parent.scrollTop - parent.clientTop;
        const childHeight = childRect.height / scale;
        const headerHeight = this.stickyHeaderHeight(parent, headerId);
        const target = childTop - (parent.clientHeight - childHeight + headerHeight) / 2;

        return this.reserveEndSpace(parent, target);
    }

    // The items at the end of the list can't reach the middle of the parent, because there is nothing below them to scroll over.
    // The parent gets as much padding at its end as the centering needs, so the last items are centered like the others.
    // A parent that does not scroll gets none. The padding is adjusted by the next call, so it only stays as long as it is needed.
    reserveEndSpace(parent, target) {
        const current = parseFloat(parent.style.paddingBottom) || 0;
        const baseMax = Math.max(0, parent.scrollHeight - parent.clientHeight - current);
        const needed = baseMax > 0 ? Math.max(0, Math.ceil(target - baseMax)) : 0;

        if (needed !== current) {
            parent.style.paddingBottom = needed > 0 ? needed + "px" : "";
        }

        return Math.max(0, target);
    }

    // Centers the child like scrollToMiddle, but at once and without retries, and reports what happened.
    // Returns -1 when the child is not rendered, 1 when the parent was scrolled and 0 when the child is already centered or the parent can't scroll further.
    // It is used to fine-tune the scroll position of a virtualized list, where the offset of a row that is not rendered is only an estimate.
    centerChild(parentId, childId, headerId = null) {
        const parent = document.getElementById(parentId);
        const child = document.getElementById(childId);

        if (!parent || !child || !child.offsetParent) {
            return -1;
        }

        const top = this.middleOffset(parent, child, headerId);

        if (Math.abs(top - parent.scrollTop) <= 1) {
            return 0;
        }

        parent.scrollTo({ top: top, behavior: "instant" });
        return 1;
    }

    // A virtualized list only re-checks which rows to render on a user scroll input. After a programmatic scroll it can keep showing a blank area,
    // so a wheel event on the list makes it observe its spacers again, like a real wheel scroll does. The event does not scroll anything.
    refreshVirtualize(parentId) {
        const parent = document.getElementById(parentId);
        const list = parent ? parent.querySelector(".mud-combobox-list") || parent : null;

        if (list) {
            list.dispatchEvent(new WheelEvent("wheel", { bubbles: true }));
        }
    }

    // The height of the sticky header inside the parent, 0 when there is none.
    stickyHeaderHeight(parent, headerId) {
        const header = headerId ? document.getElementById(headerId) : null;
        return header && parent.contains(header) ? header.offsetHeight : 0;
    }

    // Unlike the core scroll manager, this never falls back to scrolling the document when the element is missing.
    // The popover content may not be in the DOM or visible yet right after the menu opens, so it retries for a few frames.
    // The top is the offset that centers the target in the whole parent. The sticky header covers the top of the parent and the list is below it,
    // so the offset moves by half of the header to center the target in the part that is visible.
    // A group that was just expanded is not rendered yet, so the list is too short to reach the offset. It retries until the offset is reached.
    // A newer call for the same parent cancels the retries of the older one.
    scrollToOffset(parentId, top, attempts = 10, instant = false, headerId = null, token = null) {
        if (token === null) {
            token = {};
            this._latestScrollRequests.set(parentId, token);
        }
        else if (this._latestScrollRequests.get(parentId) !== token) {
            return;
        }

        let parent = document.getElementById(parentId);

        if (!parent || !parent.offsetParent) {
            if (attempts > 0) {
                requestAnimationFrame(() => this.scrollToOffset(parentId, top, attempts - 1, instant, headerId, token));
            }
            return;
        }

        const target = top + this.stickyHeaderHeight(parent, headerId) / 2;
        this.reserveEndSpace(parent, target);

        if (instant && parent.scrollHeight > parent.clientHeight) {
            parent.scrollTo({ top: target, behavior: "instant" });
        }
        else {
            parent.scrollTop = target;
        }

        if (Math.abs(parent.scrollTop - target) > 1 && attempts > 0) {
            requestAnimationFrame(() => this.scrollToOffset(parentId, top, attempts - 1, instant, headerId, token));
        }
    }

    // Focuses the input and selects its text. A closed combobox popover is only hidden with visibility, and a hidden element can't take focus.
    // Right after the menu opens the popover may not be visible yet, so it waits for a few frames until it is.
    focusAndSelect(element, attempts = 10) {
        if (!element || !element.isConnected) {
            return;
        }

        if (getComputedStyle(element).visibility === "hidden") {
            if (attempts > 0) {
                requestAnimationFrame(() => this.focusAndSelect(element, attempts - 1));
            }
            return;
        }

        element.focus({ preventScroll: true });
        if (typeof element.select === "function") {
            element.select();
        }
    }

    // Keeps --mud-combobox-sticky-top of the scroll container equal to the height of its sticky header (search and select all),
    // so that sticky group headers stay visible below it instead of being covered. A header outside of the scroll container covers nothing.
    observeStickyHeader(parentId, headerId) {
        const parent = document.getElementById(parentId);
        const header = document.getElementById(headerId);
        if (!parent || !header) {
            return;
        }

        const update = () => parent.style.setProperty("--mud-combobox-sticky-top", (parent.contains(header) ? header.offsetHeight : 0) + "px");
        const current = parent._stickyHeaderObserver;
        if (current && current.header === header) {
            // The style attribute may have been rewritten by a render.
            update();
            return;
        }

        if (current) {
            current.observer.disconnect();
        }
        const observer = new ResizeObserver(update);
        observer.observe(header);
        parent._stickyHeaderObserver = { header, observer };
        update();
    }

    // A virtualized grouped list removes the header row of a group once it is scrolled out of the rendered range, and with it the sticky header.
    // This reports the group (data-mud-group) of the first row that is visible at the top, so the combobox can pin that header. It only calls back when the group changes.
    // The rows change while scrolling, filtering and expanding, so a scroll and a change of the children both trigger a check.
    observeGroupPin(parentId, dotNetRef, pinned = null) {
        const parent = document.getElementById(parentId);
        if (!parent) {
            return;
        }

        const current = parent._groupPin;
        if (current) {
            // Every call brings a new reference of the same component, and the group it shows now.
            current.dotNetRef = dotNetRef;
            current.last = pinned;
            current.update();
            return;
        }

        const state = { dotNetRef, last: pinned, frame: 0, observer: null, update: null, dispose: null };
        const check = () => {
            state.frame = 0;
            if (!parent.isConnected || parent.clientHeight === 0) {
                return;
            }

            const top = parent.getBoundingClientRect().top + parent.clientTop;
            let group = null;
            for (const row of parent.querySelectorAll("[data-mud-group]")) {
                if (row.closest(".mud-combobox-pinned-group")) {
                    continue;
                }
                if (row.getBoundingClientRect().bottom > top + 0.5) {
                    group = row.getAttribute("data-mud-group") || null;
                    break;
                }
            }

            if (group === state.last) {
                return;
            }
            state.last = group;
            state.dotNetRef.invokeMethodAsync("SetPinnedGroupAsync", group).catch(() => state.dispose());
        };
        state.update = () => {
            if (!state.frame) {
                state.frame = requestAnimationFrame(check);
            }
        };
        state.dispose = () => {
            parent.removeEventListener("scroll", state.update);
            state.observer.disconnect();
            cancelAnimationFrame(state.frame);
            parent._groupPin = null;
        };

        parent.addEventListener("scroll", state.update, { passive: true });
        state.observer = new MutationObserver(state.update);
        state.observer.observe(parent, { childList: true, subtree: true });
        parent._groupPin = state;
        state.update();
    }

    unobserveGroupPin(parentId) {
        const parent = document.getElementById(parentId);
        if (parent && parent._groupPin) {
            parent._groupPin.dispose();
        }
    }
};
window.mudScrollManagerExtended = new MudScrollManagerExtended();

// A height-limited presenter (data-mud-wheel-step) shows only a line or a few: a wheel notch (about 100px) would skip several lines of values.
// So a notch scrolls to the next or previous line of values or chips. It is a document listener, so it keeps working when Blazor recreates the element.
{
    // The top of every rendered line of chips or values, in scroll coordinates. The virtualizer replaces estimated spacers by real chunks while scrolling,
    // so line positions can't be calculated from the scroll position: they are measured from the rendered elements.
    const lineTops = el => {
        const elTop = el.getBoundingClientRect().top + el.clientTop;
        const tops = new Set();
        for (const item of el.querySelectorAll(".mud-chip, .mud-combobox-presenter-value")) {
            const style = getComputedStyle(item);
            const isChip = item.classList.contains("mud-chip");
            const lineHeight = parseFloat(style.lineHeight);
            for (const rect of item.getClientRects()) {
                let offset = 0;
                if (isChip) {
                    offset = parseFloat(style.marginTop) || 0;
                }
                else if (lineHeight > rect.height) {
                    offset = (lineHeight - rect.height) / 2;
                }
                tops.add(Math.round(rect.top - elTop + el.scrollTop - offset));
            }
        }
        return [...tops].sort((a, b) => a - b);
    };

    // The presenter the wheel acts on. The whole input control counts as hovering it: it is only a line or a few high, so a wheel over the padding, label or adornments would scroll the page.
    const findPresenter = target => {
        const hovered = target instanceof Element ? target : null;
        return hovered?.closest("[data-mud-wheel-step]") ?? hovered?.closest(".mud-input-control")?.querySelector("[data-mud-wheel-step]") ?? null;
    };

    // The distance of one line, used when no line is rendered in the scroll direction yet (the virtualizer is catching up).
    const lineStep = el => {
        const chip = el.querySelector(".mud-chip");
        const step = chip ? chip.offsetHeight : parseFloat(getComputedStyle(el).lineHeight);
        return step > 0 ? step : el.clientHeight;
    };

    let remainder = 0;
    let remainderOwner = null;
    let lastWheel = 0;
    let lastEdgeWheel = 0;

    // Like the cursor keys, the start and end wrap around: scrolling past one edge continues at the other. WrapMouseWheel turns it on (data-mud-wheel-wrap="true").
    // A mouse notch wraps at once. Trackpad momentum would cycle through the list, so a trackpad gesture wraps only after a pause.
    const wrapAtEdge = (e, el, dir, now, paused) => {
        const notch = e.deltaMode !== 0 || Math.abs(e.deltaY) >= 100;
        const wrap = paused || (notch && now - lastEdgeWheel > 250);
        lastEdgeWheel = now;
        if (wrap) {
            el.scrollTo({ top: dir > 0 ? 0 : el.scrollHeight, behavior: "instant" });
        }
    };

    document.addEventListener("wheel", e => {
        // Ctrl is browser zoom, and a mostly horizontal gesture is not meant to scroll lines.
        if (e.defaultPrevented || e.ctrlKey || e.deltaY === 0 || Math.abs(e.deltaX) > Math.abs(e.deltaY)) {
            return;
        }

        const el = findPresenter(e.target);
        const dir = e.deltaY > 0 ? 1 : -1;
        const now = performance.now();
        const paused = now - lastWheel > 250;
        lastWheel = now;

        if (!el) {
            // The dropdown list scrolls natively, only its edges are taken over.
            const list = e.target instanceof Element ? e.target.closest(".mud-combobox-list") : null;
            if (list && list.dataset.mudWheelWrap === "true" && list.scrollHeight > list.clientHeight && (dir > 0 ? list.scrollTop + list.clientHeight >= list.scrollHeight - 1 : list.scrollTop <= 0)) {
                e.preventDefault();
                wrapAtEdge(e, list, dir, now, paused);
            }
            return;
        }

        if (el.scrollHeight <= el.clientHeight) {
            return;
        }

        if (remainderOwner !== el) {
            remainderOwner = el;
            remainder = 0;
        }

        const atEnd = dir > 0 ? el.scrollTop + el.clientHeight >= el.scrollHeight - 1 : el.scrollTop <= 0;
        // The page must not scroll while the presenter does, nor when it has reached its start or end.
        e.preventDefault();
        if (atEnd) {
            remainder = 0;
            if (el.dataset.mudWheelWrap === "true") {
                wrapAtEdge(e, el, dir, now, paused);
            }
            return;
        }

        if (Math.sign(remainder) !== dir) {
            remainder = 0;
        }
        // Trackpads send many small deltas: a step is made for every 40px of them, a mouse notch is one step.
        remainder += e.deltaMode === 0 ? e.deltaY : e.deltaY * 40;
        if (Math.abs(remainder) < 40) {
            return;
        }
        remainder = 0;

        // A partly visible line counts as the line above the next one, so scrolling up completes it and scrolling down skips to the next.
        const current = el.scrollTop;
        const tops = lineTops(el);
        const target = (dir > 0 ? tops.find(t => t > current + 1) : tops.findLast(t => t < current - 1)) ?? current + dir * lineStep(el);

        el.scrollTo({ top: target, behavior: "instant" });
    }, { passive: false });

    // Page Up/Down move the active item of an open combobox menu, they must never scroll the page. The combobox key interceptor only sees keys while the focus is inside the input,
    // but the focus can also be on the body, a list item or a button of the popover. Textareas and editable content keep the keys for themselves.
    document.addEventListener("keydown", e => {
        if ((e.key !== "PageUp" && e.key !== "PageDown") || e.defaultPrevented) {
            return;
        }

        const target = e.target instanceof Element ? e.target : null;
        if (target?.closest("textarea, [contenteditable='true']")) {
            return;
        }

        if (document.querySelector(".mud-popover-open:not(.mud-combobox-popover-closed) .mud-combobox-list")) {
            e.preventDefault();
        }
    });
}

function auto_size(element) {
    element.style.height = "5px";
    element.style.height = (element.scrollHeight + 4) + "px";
}

function getcss(classe, cssprop) {
    const element = document.querySelector(classe);
    return element.style.getPropertyValue(cssprop);
}

function setcss(classe, cssprop, value) {
    const elements = document.querySelectorAll(classe);

    for (let i = 0; i < elements.length; i++) {
        elements[i].style.setProperty(cssprop, value);
    }
}


window.mudTeleport = {
    teleport: (source, to) => {
        const target = document.querySelector(to);
        if (!target) {
            //throw new Error(`teleport: ${to} is not found on the DOM`);
            return "not found";
        }
        target.appendChild(source);
        return "ok";
    },

    removeFromDOM: (el) => {
        if (el && el.__internalId !== null) el.remove();
    },
};

class MudSignaturePadManager {
    constructor() {
        this.pads = [];
    }

    addPad(dotnetRef, canvasRef, canvasOption) {
        const signaturePad = new MudSignaturePad(dotnetRef, canvasRef, canvasOption);
        signaturePad.init();
        this.pads.push(signaturePad);
    }

    togglePadEraser(canvasRef) {
        const pad = this.getPad(canvasRef);
        if (pad) pad.toggleEraser();
    }

    disposePad(canvasRef) {
        const pad = this.getPad(canvasRef);
        if (pad) pad.dispose();
    }

    clearPad(canvasRef) {
        const pad = this.getPad(canvasRef);
        if (pad) pad.clear(true);
    }

    downloadPadImage(canvasRef) {
        const pad = this.getPad(canvasRef);
        if (pad) pad.download();
    }

    getBase64(canvasRef) {
        const pad = this.getPad(canvasRef);
        if (pad) return pad.getBase64();
    }

    updatePadOptions(canvasRef, options) {
        const pad = this.getPad(canvasRef);
        if (pad) pad.setOptions(options);
    }

    updatePadImage(canvasRef, base64Src) {
        const pad = this.getPad(canvasRef);
        if (pad) {
            if (!base64Src.startsWith("data:image/png;base64,")) {
                base64Src = `data:image/png;base64,${base64Src}`;
            }
            pad.updateImage(base64Src);
        }
    }

    setCanvasSize(canvasRef) {
        const pad = this.getPad(canvasRef);
        if (pad) {
            pad.updateCanvasSize();
        }
    }

    getPad(canvasRef) {
        return this.pads.find(x => x.canvas.id === canvasRef.id) || null;
    }
}

class MudSignaturePad {
    constructor(dotnetRef, canvasRef, canvasOption) {
        this.canvas = canvasRef;
        this.options = canvasOption;
        this.isMouseDown = false;
        this.isErasing = false;
        this.memCanvas = document.createElement('canvas');
        this.points = [];
        this.dotnetRef = dotnetRef;
        this.onPointerDown = this.handlePointerDown.bind(this);
        this.onPointerMove = this.handlePointerMove.bind(this);
        this.onPointerUp = this.handlePointerUp.bind(this);
        this.onPointerLeave = this.stopDrawing.bind(this);
    }

    get ctx() {
        return this.canvas.getContext('2d');
    }

    get memCtx() {
        return this.memCanvas.getContext('2d');
    }

    init() {
        this.setCanvasSize();
        this.setOptions(this.options);

        this.canvas.addEventListener("pointerdown", this.onPointerDown, { passive: false });
        this.canvas.addEventListener("pointermove", this.onPointerMove, { passive: false });
        this.canvas.addEventListener("pointerup", this.onPointerUp, { passive: false });
        this.canvas.addEventListener("pointerleave", this.onPointerLeave);

        this.canvas.style.touchAction = 'none';
        this.setPencilCursor();
    }

    dispose() {
        this.canvas.removeEventListener("pointerdown", this.onPointerDown);
        this.canvas.removeEventListener("pointermove", this.onPointerMove);
        this.canvas.removeEventListener("pointerup", this.onPointerUp);
        this.canvas.removeEventListener("pointerleave", this.onPointerLeave);
    }

    setCanvasSize() {
        const parent = this.canvas.parentElement;
        if (!parent) return;
        const parentRect = parent.getBoundingClientRect();
        this.canvas.width = parentRect.width;
        this.canvas.height = parentRect.height;
        this.memCanvas.width = parentRect.width;
        this.memCanvas.height = parentRect.height;
    }

    updateCanvasSize() {
        const parent = this.canvas.parentElement;
        if (!parent) return;

        const parentRect = parent.getBoundingClientRect();
        const newWidth = parentRect.width;
        const newHeight = parentRect.height;

        // 1. Mevcut çizimi geçici bir canvas'a taşı
        const oldCanvas = document.createElement('canvas');
        oldCanvas.width = this.canvas.width;
        oldCanvas.height = this.canvas.height;
        const oldCtx = oldCanvas.getContext('2d');
        oldCtx.drawImage(this.canvas, 0, 0);

        // 2. Canvas boyutunu güncelle
        this.canvas.width = newWidth;
        this.canvas.height = newHeight;
        this.memCanvas.width = newWidth;
        this.memCanvas.height = newHeight;

        // 3. Eski çizimi geri aktar
        this.ctx.drawImage(oldCanvas, 0, 0);
        this.memCtx.drawImage(oldCanvas, 0, 0);
    }


    getBase64() {
        return this.canvas.toDataURL();
    }

    updateImage(base64) {
        this.clear(true);
        const image = new Image();
        image.onload = () => {
            this.ctx.drawImage(image, 0, 0);
            this.memCtx.drawImage(image, 0, 0);
        };
        image.src = base64;
    }

    download() {
        const link = document.createElement('a');
        link.download = 'signature.png';
        link.href = this.getBase64();
        link.click();
        link.remove();
    }

    clear(both) {
        this.ctx.clearRect(0, 0, this.canvas.width, this.canvas.height);
        if (both) {
            this.memCtx.clearRect(0, 0, this.canvas.width, this.canvas.height);
        }
    }

    setOptions(options) {
        this.options = options;

        const applyOptions = (ctx) => {
            ctx.lineWidth = options.lineWidth;
            ctx.lineJoin = options.lineJoin;
            ctx.lineCap = options.lineCap;
            ctx.strokeStyle = options.strokeStyle;
        };

        applyOptions(this.ctx);
        applyOptions(this.memCtx);
    }


    toggleEraser() {
        this.isErasing = !this.isErasing;
        this.isErasing ? this.setEraserCursor() : this.setPencilCursor();
    }

    setPencilCursor() {
        this.canvas.style.cursor = "url('_content/CodeBeam.MudBlazor.Extensions/pencil.cur'), auto";
    }

    setEraserCursor() {
        this.canvas.style.cursor = "url('_content/CodeBeam.MudBlazor.Extensions/eraser.cur'), auto";
    }

    handlePointerDown(e) {
        e.preventDefault();
        this.isMouseDown = true;
        const { offsetX, offsetY } = e;
        this.points = [{ x: offsetX, y: offsetY }];
    }

    handlePointerMove(e) {
        if (!this.isMouseDown) return;
        e.preventDefault();

        const { offsetX, offsetY } = e;
        if (!this.isErasing) {
            this.clear();
            this.ctx.drawImage(this.memCanvas, 0, 0);
            this.points.push({ x: offsetX, y: offsetY });
            this.drawPoints(this.ctx, this.points);
        } else {
            this.ctx.clearRect(offsetX - 10, offsetY - 10, 23, 23);
        }
    }

    handlePointerUp(e) {
        e.preventDefault();
        this.stopDrawing();
    }

    stopDrawing() {
        if (!this.isMouseDown) return;
        this.isMouseDown = false;
        this.memCtx.clearRect(0, 0, this.memCanvas.width, this.memCanvas.height);
        this.memCtx.drawImage(this.canvas, 0, 0);
        this.points = [];
    }

    drawPoints(ctx, points) {
        if (points.length < 2) return;

        if (points.length < 6) {
            const p = points[0];
            ctx.beginPath();
            ctx.lineWidth = this.options.lineWidth;
            ctx.strokeStyle = this.options.strokeStyle;
            ctx.arc(p.x, p.y, ctx.lineWidth / 2, 0, Math.PI * 2, true);
            ctx.fill();
            ctx.closePath();
            this.pushUpdateToBlazorComponent();
            return;
        }

        ctx.beginPath();
        ctx.moveTo(points[0].x, points[0].y);

        for (let i = 1; i < points.length - 2; i++) {
            const c = (points[i].x + points[i + 1].x) / 2;
            const d = (points[i].y + points[i + 1].y) / 2;
            ctx.quadraticCurveTo(points[i].x, points[i].y, c, d);
        }

        ctx.quadraticCurveTo(
            points[points.length - 2].x,
            points[points.length - 2].y,
            points[points.length - 1].x,
            points[points.length - 1].y
        );

        ctx.stroke();
        this.pushUpdateToBlazorComponent();
    }

    pushUpdateToBlazorComponent() {
        this.dotnetRef.invokeMethodAsync("SignatureDataChangedAsync");
    }
}

window.mudSignaturePad = new MudSignaturePadManager();

window.mudBeforeInput = {
    attach: (element, dotNetRef) => {
        if (!element) return;

        element.addEventListener("beforeinput", e => {
            dotNetRef.invokeMethodAsync("OnBeforeInput", {
                data: e.data,
                inputType: e.inputType,
                isComposing: e.isComposing
            }).then(prevent => {
                if (prevent === true) {
                    e.preventDefault();
                }
            });
        });
    }
};
