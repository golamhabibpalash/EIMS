/*
 * PhotoCropper: crop / adjust a profile photo before it is uploaded.
 *
 * PhotoCropper.attach({
 *   input: '#empImage',          // <input type="file">; receives the cropped JPEG
 *   preview: '#blah',            // <img> that shows the result
 *   adjustButton: '#blahAdjust', // optional: re-opens the cropper (also for the photo already saved)
 *   aspect: 5 / 6,               // width / height of the frame
 *   outputWidth: 600,            // pixels of the saved photo
 *   maxBytes: 1024 * 1024,       // the server's limit; the JPEG is compressed under it
 *   labels: { ... }              // screen text (translated by the view)
 * });
 *
 * No dependencies: plain canvas + pointer events, its own small dialog, so it works in every layout.
 */
(function (window, document) {
    'use strict';

    var STAGE = 340;          // size of the square work area in the dialog (css px)
    var FRAME_MARGIN = 30;    // space around the crop frame inside the work area
    var MAX_PICK_BYTES = 20 * 1024 * 1024; // a picked photo may be large; the crop is compressed

    var defaults = {
        aspect: 5 / 6,
        outputWidth: 600,
        maxBytes: 1024 * 1024,
        labels: {
            title: 'Crop / adjust photo',
            hint: 'Drag the photo to move it. Use the slider or the mouse wheel to zoom.',
            zoom: 'Zoom',
            rotateLeft: 'Rotate left',
            rotateRight: 'Rotate right',
            fit: 'Fit whole photo',
            reset: 'Reset',
            apply: 'Use this photo',
            cancel: 'Cancel',
            badType: 'Photo must be a PNG or JPG image.',
            tooLarge: 'This photo is too large to open.',
            loadFailed: 'Could not open this photo.'
        }
    };

    function $(sel) { return typeof sel === 'string' ? document.querySelector(sel) : sel; }

    function el(tag, attrs, children) {
        var node = document.createElement(tag);
        Object.keys(attrs || {}).forEach(function (k) {
            if (k === 'style') node.style.cssText = attrs[k];
            else if (k === 'text') node.textContent = attrs[k];
            else node.setAttribute(k, attrs[k]);
        });
        (children || []).forEach(function (c) { node.appendChild(c); });
        return node;
    }

    function notify(msg) {
        if (window.alertify) window.alertify.error(msg); else window.alert(msg);
    }

    function injectStyles() {
        if (document.getElementById('photo-cropper-styles')) return;
        var css =
            '.pc-backdrop{position:fixed;inset:0;background:rgba(15,23,42,.55);z-index:20000;display:flex;align-items:center;justify-content:center;padding:12px}' +
            '.pc-dialog{background:#fff;border-radius:10px;box-shadow:0 20px 50px rgba(0,0,0,.3);width:100%;max-width:420px;overflow:hidden;font-size:14px}' +
            '.pc-head{display:flex;align-items:center;justify-content:space-between;padding:12px 16px;border-bottom:1px solid #e5e7eb;font-weight:600}' +
            '.pc-close{border:0;background:none;font-size:22px;line-height:1;cursor:pointer;color:#6b7280}' +
            '.pc-body{padding:14px 16px}' +
            '.pc-stage{display:block;margin:0 auto;border-radius:6px;background:#f1f5f9;touch-action:none;cursor:grab;max-width:100%}' +
            '.pc-stage.pc-dragging{cursor:grabbing}' +
            '.pc-hint{color:#6b7280;font-size:12px;text-align:center;margin:8px 0 10px}' +
            '.pc-zoom{display:flex;align-items:center;gap:10px;margin-bottom:10px}' +
            '.pc-zoom input{flex:1}' +
            '.pc-tools{display:flex;flex-wrap:wrap;gap:6px;justify-content:center}' +
            '.pc-tools button,.pc-foot button{border:1px solid #d1d5db;background:#fff;border-radius:6px;padding:5px 10px;cursor:pointer;font-size:13px}' +
            '.pc-tools button:hover{background:#f3f4f6}' +
            '.pc-foot{display:flex;justify-content:flex-end;gap:8px;padding:12px 16px;border-top:1px solid #e5e7eb;background:#f9fafb}' +
            '.pc-foot .pc-apply{background:#2563eb;border-color:#2563eb;color:#fff}' +
            '.pc-foot .pc-apply:hover{background:#1d4ed8}' +
            '.pc-adjust{margin-top:6px}';
        document.head.appendChild(el('style', { id: 'photo-cropper-styles', text: css }));
    }

    function attach(options) {
        var opts = Object.assign({}, defaults, options || {});
        opts.labels = Object.assign({}, defaults.labels, (options || {}).labels || {});
        var input = $(opts.input), preview = $(opts.preview), adjustBtn = $(opts.adjustButton);
        if (!input || !preview) return null;
        injectStyles();

        // The photo the crop is taken from: the last picked file, or the one already saved.
        var source = null;          // { url, revoke }
        var applying = false;       // true while we put the cropped file back into the input
        var lastGoodFiles = null;   // the input's files before the current pick (restored on cancel)

        input.addEventListener('change', function (e) {
            if (applying) return;
            var file = input.files && input.files[0];
            if (!file) return;
            e.stopImmediatePropagation(); // the page's own preview / 1 MB check would refuse a large photo
            if (!/^image\/(png|jpe?g)$/i.test(file.type) || !/\.(png|jpe?g)$/i.test(file.name)) {
                notify(opts.labels.badType);
                restoreInput();
                return;
            }
            if (file.size > MAX_PICK_BYTES) {
                notify(opts.labels.tooLarge);
                restoreInput();
                return;
            }
            setSource(URL.createObjectURL(file), true);
            open(true);
        }, true);

        if (adjustBtn) {
            adjustBtn.addEventListener('click', function (e) {
                e.preventDefault();
                if (!source) {
                    var current = preview.getAttribute('src');
                    if (!current || current === '#') return;
                    setSource(preview.src, false);
                }
                open(false);
            });
        }

        function setSource(url, revocable) {
            if (source && source.revoke) URL.revokeObjectURL(source.url);
            source = { url: url, revoke: revocable };
        }

        function restoreInput() {
            applying = true;
            try {
                if (lastGoodFiles) input.files = lastGoodFiles; else input.value = '';
            } finally { applying = false; }
        }

        function open(isNewPick) {
            var img = new Image();
            img.onload = function () { showDialog(img, isNewPick); };
            img.onerror = function () {
                notify(opts.labels.loadFailed);
                if (isNewPick) restoreInput();
            };
            img.src = source.url;
        }

        function showDialog(img, isNewPick) {
            var L = opts.labels;
            var dpr = window.devicePixelRatio || 1;
            var frameH = STAGE - FRAME_MARGIN * 2;
            var frameW = frameH * opts.aspect;
            if (frameW > STAGE - FRAME_MARGIN * 2) { frameW = STAGE - FRAME_MARGIN * 2; frameH = frameW / opts.aspect; }
            var frame = { x: (STAGE - frameW) / 2, y: (STAGE - frameH) / 2, w: frameW, h: frameH };

            var canvas = el('canvas', { 'class': 'pc-stage', width: STAGE * dpr, height: STAGE * dpr, style: 'width:' + STAGE + 'px;height:' + STAGE + 'px', 'aria-label': L.title });
            var ctx = canvas.getContext('2d');
            var zoom = el('input', { type: 'range', min: '0', max: '1000', step: '1', 'aria-label': L.zoom });
            var btn = function (text, cls) { return el('button', { type: 'button', 'class': cls || '', text: text }); };
            var bLeft = btn(L.rotateLeft), bRight = btn(L.rotateRight), bFit = btn(L.fit), bReset = btn(L.reset);
            var bCancel = btn(L.cancel), bApply = btn(L.apply, 'pc-apply');
            var bClose = el('button', { type: 'button', 'class': 'pc-close', 'aria-label': L.cancel, text: '×' });

            var dialog = el('div', { 'class': 'pc-dialog', role: 'dialog', 'aria-modal': 'true' }, [
                el('div', { 'class': 'pc-head' }, [el('span', { text: L.title }), bClose]),
                el('div', { 'class': 'pc-body' }, [
                    canvas,
                    el('div', { 'class': 'pc-hint', text: L.hint }),
                    el('div', { 'class': 'pc-zoom' }, [el('span', { text: '−' }), zoom, el('span', { text: '+' })]),
                    el('div', { 'class': 'pc-tools' }, [bLeft, bRight, bFit, bReset])
                ]),
                el('div', { 'class': 'pc-foot' }, [bCancel, bApply])
            ]);
            var backdrop = el('div', { 'class': 'pc-backdrop' }, [dialog]);
            document.body.appendChild(backdrop);

            // State: rotation (quarter turns), scale (css px per image px), centre of the image on the stage.
            var st = { rot: 0, scale: 1, cx: STAGE / 2, cy: STAGE / 2 };
            function dims() { // image size after rotation, in image pixels
                return st.rot % 2 === 0 ? { w: img.naturalWidth, h: img.naturalHeight } : { w: img.naturalHeight, h: img.naturalWidth };
            }
            function coverScale() { var d = dims(); return Math.max(frame.w / d.w, frame.h / d.h); }
            function fitScale() { var d = dims(); return Math.min(frame.w / d.w, frame.h / d.h); }
            function minScale() { return Math.min(fitScale(), coverScale()); }
            function maxScale() { return coverScale() * 5; }

            function clamp() {
                var d = dims(), w = d.w * st.scale, h = d.h * st.scale;
                // Larger than the frame: keep the frame covered. Smaller: keep the photo inside the frame.
                var fx1 = frame.x, fx2 = frame.x + frame.w, fy1 = frame.y, fy2 = frame.y + frame.h;
                if (w >= frame.w) st.cx = Math.min(fx1 + w / 2, Math.max(fx2 - w / 2, st.cx));
                else st.cx = Math.max(fx1 + w / 2, Math.min(fx2 - w / 2, st.cx));
                if (h >= frame.h) st.cy = Math.min(fy1 + h / 2, Math.max(fy2 - h / 2, st.cy));
                else st.cy = Math.max(fy1 + h / 2, Math.min(fy2 - h / 2, st.cy));
            }

            function drawImage(c, scale, cx, cy) {
                c.save();
                c.translate(cx, cy);
                c.rotate(st.rot * Math.PI / 2);
                c.drawImage(img, -img.naturalWidth * scale / 2, -img.naturalHeight * scale / 2, img.naturalWidth * scale, img.naturalHeight * scale);
                c.restore();
            }

            function render() {
                ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
                ctx.clearRect(0, 0, STAGE, STAGE);
                ctx.fillStyle = '#ffffff';
                ctx.fillRect(frame.x, frame.y, frame.w, frame.h);
                drawImage(ctx, st.scale, st.cx, st.cy);
                // Dim everything outside the frame, then outline the frame with thirds guides.
                ctx.fillStyle = 'rgba(15,23,42,.55)';
                ctx.beginPath();
                ctx.rect(0, 0, STAGE, STAGE);
                ctx.rect(frame.x, frame.y + frame.h, frame.w, -frame.h);
                ctx.fill('evenodd');
                ctx.strokeStyle = '#fff';
                ctx.lineWidth = 2;
                ctx.strokeRect(frame.x, frame.y, frame.w, frame.h);
                ctx.strokeStyle = 'rgba(255,255,255,.45)';
                ctx.lineWidth = 1;
                ctx.beginPath();
                for (var i = 1; i < 3; i++) {
                    ctx.moveTo(frame.x + frame.w * i / 3, frame.y); ctx.lineTo(frame.x + frame.w * i / 3, frame.y + frame.h);
                    ctx.moveTo(frame.x, frame.y + frame.h * i / 3); ctx.lineTo(frame.x + frame.w, frame.y + frame.h * i / 3);
                }
                ctx.stroke();
            }

            function syncSlider() {
                var lo = Math.log(minScale()), hi = Math.log(maxScale());
                zoom.value = String(Math.round((Math.log(st.scale) - lo) / (hi - lo) * 1000));
            }

            function setScale(s, ax, ay) { // zoom around a stage point (default: frame centre)
                s = Math.max(minScale(), Math.min(maxScale(), s));
                ax = ax == null ? frame.x + frame.w / 2 : ax;
                ay = ay == null ? frame.y + frame.h / 2 : ay;
                st.cx = ax + (st.cx - ax) * s / st.scale;
                st.cy = ay + (st.cy - ay) * s / st.scale;
                st.scale = s;
                clamp(); syncSlider(); render();
            }

            function reset() {
                st.rot = 0; st.scale = coverScale();
                st.cx = frame.x + frame.w / 2; st.cy = frame.y + frame.h / 2;
                clamp(); syncSlider(); render();
            }

            zoom.addEventListener('input', function () {
                var lo = Math.log(minScale()), hi = Math.log(maxScale());
                setScale(Math.exp(lo + (hi - lo) * Number(zoom.value) / 1000));
            });
            canvas.addEventListener('wheel', function (e) {
                e.preventDefault();
                var r = canvas.getBoundingClientRect();
                var k = STAGE / r.width;
                setScale(st.scale * (e.deltaY < 0 ? 1.08 : 1 / 1.08), (e.clientX - r.left) * k, (e.clientY - r.top) * k);
            }, { passive: false });

            var drag = null;
            canvas.addEventListener('pointerdown', function (e) {
                canvas.setPointerCapture(e.pointerId);
                drag = { x: e.clientX, y: e.clientY, cx: st.cx, cy: st.cy };
                canvas.classList.add('pc-dragging');
            });
            canvas.addEventListener('pointermove', function (e) {
                if (!drag) return;
                var k = STAGE / canvas.getBoundingClientRect().width;
                st.cx = drag.cx + (e.clientX - drag.x) * k;
                st.cy = drag.cy + (e.clientY - drag.y) * k;
                clamp(); render();
            });
            function endDrag() { drag = null; canvas.classList.remove('pc-dragging'); }
            canvas.addEventListener('pointerup', endDrag);
            canvas.addEventListener('pointercancel', endDrag);

            function rotate(dir) {
                st.rot = (st.rot + dir + 4) % 4;
                st.cx = frame.x + frame.w / 2; st.cy = frame.y + frame.h / 2;
                st.scale = coverScale();
                clamp(); syncSlider(); render();
            }
            bLeft.addEventListener('click', function () { rotate(-1); });
            bRight.addEventListener('click', function () { rotate(1); });
            bFit.addEventListener('click', function () {
                st.cx = frame.x + frame.w / 2; st.cy = frame.y + frame.h / 2;
                setScale(fitScale());
            });
            bReset.addEventListener('click', reset);

            function close() {
                document.removeEventListener('keydown', onKey);
                backdrop.remove();
            }
            function cancel() {
                close();
                if (isNewPick) restoreInput();
            }
            function onKey(e) {
                if (e.key === 'Escape') cancel();
                if (e.key === 'Enter') { e.preventDefault(); apply(); }
            }
            document.addEventListener('keydown', onKey);
            bCancel.addEventListener('click', cancel);
            bClose.addEventListener('click', cancel);
            backdrop.addEventListener('mousedown', function (e) { if (e.target === backdrop) cancel(); });

            function apply() {
                bApply.disabled = true;
                var outW = opts.outputWidth, outH = Math.round(outW / opts.aspect);
                var out = document.createElement('canvas');
                out.width = outW; out.height = outH;
                var oc = out.getContext('2d');
                oc.imageSmoothingQuality = 'high';
                oc.fillStyle = '#ffffff';
                oc.fillRect(0, 0, outW, outH);
                var k = outW / frame.w;
                drawImage(oc, st.scale * k, (st.cx - frame.x) * k, (st.cy - frame.y) * k);

                var qualities = [0.92, 0.85, 0.75, 0.65, 0.5];
                (function encode(i) {
                    out.toBlob(function (blob) {
                        if (blob && blob.size > opts.maxBytes && i < qualities.length - 1) { encode(i + 1); return; }
                        if (!blob) { bApply.disabled = false; notify(L.loadFailed); return; }
                        var name = 'photo.jpg';
                        var file = new File([blob], name, { type: 'image/jpeg', lastModified: Date.now() });
                        var dt = new DataTransfer();
                        dt.items.add(file);
                        applying = true;
                        try {
                            input.files = dt.files;
                            input.dispatchEvent(new Event('change', { bubbles: true }));
                        } finally { applying = false; }
                        lastGoodFiles = input.files;
                        var url = URL.createObjectURL(blob);
                        preview.src = url;
                        preview.style.display = '';
                        if (adjustBtn) adjustBtn.style.display = '';
                        close();
                    }, 'image/jpeg', qualities[i]);
                })(0);
            }
            bApply.addEventListener('click', apply);

            reset();
            bApply.focus();
        }

        return { open: function () { if (source) open(false); } };
    }

    window.PhotoCropper = { attach: attach };
})(window, document);
