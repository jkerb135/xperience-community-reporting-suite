/**
 * The Dashboard template's styles, scoped by the rp- prefix and drawn only from tokens the admin runtime defines. It includes the
 * few react-grid-layout and react-resizable rules the grid needs, so the bundle needs no CSS loader.
 */
export const STYLES = `
.rp-page{display:flex;flex-direction:column;gap:24px;color:var(--color-text-default-on-light);min-height:100%;box-sizing:border-box;padding-bottom:40px}
.rp-sr{position:absolute;width:1px;height:1px;overflow:hidden;clip:rect(0 0 0 0);white-space:nowrap}
.rp-head{display:flex;align-items:center;gap:12px;flex-wrap:wrap}
.rp-head h1{margin:0;font-size:24px;line-height:32px;font-weight:700;flex:1 1 auto}
.rp-actions{display:flex;gap:16px}
.rp-views{display:flex;flex-wrap:wrap;align-items:flex-end;gap:12px}
.rp-views-pick{min-width:340px}
.rp-fbar{display:flex;flex-wrap:wrap;align-items:center;gap:12px}
.rp-range{display:inline-flex;align-items:center;gap:4px;font-size:14px;font-weight:500}
.rp-cmp{font-size:13px;color:var(--color-text-low-emphasis)}
.rp-ftoggle{display:flex;flex-wrap:wrap;gap:16px;margin-left:auto}
.rp-custom{max-width:360px}
.rp-custom-problem{font-size:12px;line-height:16px;color:var(--color-alert-text)}
.rp-applied{display:flex;flex-wrap:wrap;align-items:center;gap:8px;font-size:14px;outline:none}
.rp-applied:focus-visible{outline:2px solid var(--color-focus);outline-offset:4px;border-radius:4px}
.rp-hint{font-size:13px;color:var(--color-text-low-emphasis);display:flex;gap:6px;align-items:center;flex-wrap:wrap;margin:0}
.rp-kbd{display:inline-block;border:1px solid var(--color-border-default);border-bottom-width:2px;border-radius:4px;padding:0 5px;font-size:11px;line-height:16px;background:var(--color-paper-background)}
/* grid */
.rp-grid{position:relative}
.rp-cells{position:absolute;inset:0;display:grid;grid-template-columns:repeat(12,minmax(0,1fr));grid-auto-rows:80px;gap:16px;pointer-events:none}
.rp-cell{border:1px dashed var(--color-border-low-emphasis, #dfdfdf);border-radius:8px}
.rp-free{position:absolute;z-index:1;display:flex;align-items:center;justify-content:center;gap:8px;padding:0;border:2px dashed var(--color-product);border-radius:16px;box-sizing:border-box;background:var(--color-background-highlighted, #f4f2ff);color:var(--color-product);font:inherit;font-size:14px;font-weight:700;cursor:pointer}
.rp-add{display:flex;align-items:center;justify-content:center;gap:8px;height:56px;flex:none;border:2px dashed var(--color-product);border-radius:16px;background:transparent;color:var(--color-product);font:inherit;font-size:14px;font-weight:700;cursor:pointer}
.rp-add:hover{background:var(--color-background-highlighted, #f4f2ff)}
.rp-free:focus-visible,.rp-add:focus-visible{outline:2px solid var(--color-focus);outline-offset:2px}
.react-grid-layout{position:relative;transition:height 200ms ease}
.react-grid-item{transition:all 200ms ease;transition-property:left,top,width,height}
.react-grid-item.cssTransforms{transition-property:transform,width,height}
.react-grid-item.resizing,.react-grid-item.react-draggable-dragging{transition:none;z-index:3}
.react-grid-item.react-grid-placeholder{border:2px dashed var(--color-product);border-radius:16px;background:var(--color-background-highlighted, #f4f2ff);z-index:0;transition-duration:100ms;user-select:none;box-sizing:border-box}
@media (prefers-reduced-motion:reduce){.react-grid-layout,.react-grid-item{transition:none}}
.rp-stack{display:flex;flex-direction:column;gap:16px}
/* tile */
.rp-tile{background:var(--color-paper-background);border-radius:16px;box-shadow:0 8px 14px rgba(38,38,38,.08),0 0 8px rgba(38,38,38,.03);display:flex;flex-direction:column;min-width:0;min-height:0;height:100%;box-sizing:border-box;position:relative;overflow:hidden;container-type:inline-size}
.rp-thead{flex:none;display:flex;align-items:flex-start;gap:8px;padding:14px 12px 0 16px;min-height:32px}
.rp-thead h2{margin:0;font-size:15px;line-height:20px;font-weight:700;flex:1 1 auto;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;padding-top:4px}
.rp-tact{display:flex;gap:2px;opacity:0}
.rp-tile:hover .rp-tact,.rp-tile:focus-within .rp-tact{opacity:1}
.rp-tdesc{margin:0;flex:none;font-size:12px;line-height:16px;max-height:32px;color:var(--color-text-low-emphasis);padding:0 16px;display:-webkit-box;-webkit-box-orient:vertical;-webkit-line-clamp:2;overflow:hidden;overflow-wrap:anywhere}
.rp-thint{font-size:12px;line-height:16px;color:var(--color-text-low-emphasis);padding:0 16px;display:flex;gap:4px;align-items:center}
.rp-note{flex:none;display:inline-flex}
.rp-note-button{flex:none;display:inline-flex;align-items:center;gap:4px;height:24px;padding:0 4px;border:0;border-radius:12px;background:transparent;color:var(--color-text-low-emphasis);font:inherit;font-size:12px;line-height:16px;white-space:nowrap;cursor:pointer}
.rp-note-button svg{font-size:16px}
.rp-note-button:hover{background:var(--color-hover, rgba(156,136,127,.3))}
.rp-note-button:focus-visible{outline:2px solid var(--color-focus);outline-offset:-2px}
.rp-pbbar .rp-note-button{color:inherit}
.rp-note-list{position:fixed;z-index:1000;padding-top:4px;max-width:320px}
.rp-note-list ul{margin:0;padding:8px 12px;list-style:none;border-radius:8px;background:var(--color-paper-background);box-shadow:0 2px 12px rgba(0,0,0,.25);font-size:12px;line-height:20px;overflow-wrap:anywhere}
@container (max-width: 340px){.rp-thead{flex-wrap:wrap;row-gap:0}.rp-thead h2{flex-basis:calc(100% - 64px)}.rp-thead .rp-note-button{margin-left:-4px}}
.rp-tbody{flex:1 1 auto;min-height:0;padding:8px 16px 14px;display:flex;flex-direction:column;gap:6px;overflow:hidden}
.rp-ib{width:24px;height:24px;display:inline-flex;align-items:center;justify-content:center;border:0;background:transparent;border-radius:50%;cursor:pointer;color:var(--color-text-default-on-light);padding:0;font-size:16px}
.rp-ib:hover{background:var(--color-hover, rgba(156,136,127,.3))}
.rp-ib[aria-pressed=true]{background:var(--color-background-selected, #e0dcff);color:var(--color-product)}
.rp-ib:focus-visible,.rp-scroll:focus-visible,.rp-card:focus-visible{outline:none;box-shadow:0 0 0 1px #fff,0 0 0 3px var(--color-focus)}
.rp-kpi{font-size:32px;line-height:40px;font-weight:700}
.rp-delta{margin-top:auto;font-size:13px;font-weight:500;display:flex;flex-wrap:wrap;gap:0 4px;align-items:center}
.rp-better{color:var(--color-success-text)}.rp-worse{color:var(--color-alert-text)}.rp-mut{color:var(--color-text-low-emphasis);font-weight:400}
.rp-chart{flex:1 1 auto;min-height:60px;position:relative}
.rp-legend{display:flex;flex-wrap:wrap;gap:4px 14px;font-size:12px;color:var(--color-text-low-emphasis)}
.rp-legend span{display:inline-flex;align-items:center;gap:6px;white-space:nowrap}
.rp-sw{width:10px;height:10px;border-radius:2px;display:inline-block;flex:none}
.rp-dn{display:flex;gap:16px;align-items:center;flex:1 1 auto;min-height:0}
.rp-dn .rp-chart{width:170px;height:170px;flex:none}
.rp-lg{flex:1 1 auto;min-width:0}
.rp-lg-row{display:flex;gap:8px;align-items:center;font-size:12px;line-height:22px}
.rp-lgb{font:inherit;color:inherit;background:none;border:0;padding:0 4px;margin:0 -4px;border-radius:4px;cursor:pointer;text-align:left;display:inline-flex;align-items:center;gap:6px;white-space:nowrap}
.rp-lgb.rp-lg-row{display:flex;width:calc(100% + 8px)}
.rp-lgb:hover{text-decoration:underline}
.rp-lgb:focus-visible{outline:2px solid var(--color-focus);outline-offset:1px}
.rp-lgb[aria-pressed="true"]{font-weight:700}
.rp-menu{position:fixed;z-index:1000;display:flex;flex-direction:column;min-width:160px;max-width:320px;max-height:calc(100vh - 16px);overflow-y:auto;box-sizing:border-box;padding:4px;border-radius:8px;background:var(--color-paper-background);box-shadow:0 2px 12px rgba(0,0,0,.25);outline:none}
.rp-menu button{font:inherit;font-size:14px;line-height:20px;color:var(--color-text-default-on-light);background:none;border:0;border-radius:6px;padding:8px 12px;text-align:left;cursor:pointer;overflow-wrap:anywhere}
.rp-menu button:hover{background:var(--color-divider-default)}
.rp-menu button:focus-visible{outline:2px solid var(--color-focus);outline-offset:-2px}
.rp-lg-name{flex:1 1 auto;white-space:nowrap}
.rp-lg-val{white-space:nowrap;font-variant-numeric:tabular-nums;color:var(--color-text-low-emphasis)}
.rp-fn-rate{display:block;white-space:normal;line-height:16px;color:var(--color-text-low-emphasis)}
.rp-lg-row:has(.rp-fn-rate){align-items:flex-start}
/* A tile too narrow for the legend beside the donut stacks it below. */
@container (max-width: 460px){.rp-dn{flex-direction:column;align-items:stretch;gap:8px}.rp-dn .rp-chart{width:116px;height:116px;align-self:center}.rp-lg-row{line-height:20px}}
.rp-scroll{flex:1 1 auto;min-height:0;overflow:auto}
.rp-text{font-size:14px;line-height:20px;white-space:pre-wrap;overflow-wrap:break-word}
.rp-dt{width:100%;border-collapse:collapse;font-size:13px}
.rp-dt th{font-weight:400;color:var(--color-text-low-emphasis);text-align:left;padding:6px 8px;border-bottom:1px solid var(--color-divider-default);white-space:nowrap;position:sticky;top:0;background:var(--color-paper-background)}
.rp-dt td{padding:0 8px;height:36px;border-bottom:1px solid var(--color-divider-default);white-space:nowrap}
.rp-dt .rp-n{text-align:right;font-variant-numeric:tabular-nums}
.rp-tfoot{font-size:12px;color:var(--color-text-low-emphasis)}
.rp-state{flex:1 1 auto;display:flex;flex-direction:column;align-items:center;justify-content:center;text-align:center;gap:8px;padding:8px 16px 16px;font-size:13px;line-height:18px;color:var(--color-text-low-emphasis)}
.rp-state strong{color:var(--color-text-default-on-light);font-size:14px}
.rp-bad{color:var(--color-alert-icon)}.rp-warn{color:var(--color-warning-icon)}
.rp-code{font-family:Consolas,monospace;font-size:12px;background:var(--color-background-subtle, #f5f5f5);border-radius:4px;padding:2px 6px;color:var(--color-text-default-on-light)}
.rp-tile.rp-needs{outline:2px solid var(--color-warning-background-high-emphasis)}
/* Edit mode: a resting tile looks as in view mode. Hover, focus inside, a drag or a resize show the Page Builder-style bar, the outline
   and the resize corner. opacity, not display, keeps the bar's buttons in the tab order. */
.rp-ed:hover,.rp-ed:focus-within,.rp-ed.rp-active{outline:1px solid var(--color-product);box-shadow:0 8px 16px rgba(38,38,38,.16),0 0 8px rgba(38,38,38,.03)}
.rp-pbbar{position:absolute;top:0;left:0;right:0;z-index:2;display:flex;align-items:center;height:32px;padding:0 4px;background:var(--color-product);color:var(--color-text-default-on-dark);font-size:13px;opacity:0}
.rp-pbbar .rp-t{flex:1 1 auto;min-width:0;margin:0 8px;overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.rp-pbbar .rp-ib{color:var(--color-text-default-on-dark);border-radius:4px}
.rp-pbbar .rp-ib:hover{background:rgba(255,255,255,.2)}
.rp-move{cursor:grab}
.rp-rhandle{position:absolute;z-index:3;padding:0}
.rp-rh-n,.rp-rh-s{left:12px;right:12px;height:8px;cursor:ns-resize}.rp-rh-n{top:-4px}.rp-rh-s{bottom:-4px}
.rp-rh-e,.rp-rh-w{top:12px;bottom:12px;width:8px;cursor:ew-resize}.rp-rh-e{right:-4px}.rp-rh-w{left:-4px}
.rp-rh-ne,.rp-rh-nw,.rp-rh-sw{width:12px;height:12px}.rp-rh-ne{top:-4px;right:-4px;cursor:nesw-resize}.rp-rh-nw{top:-4px;left:-4px;cursor:nwse-resize}.rp-rh-sw{bottom:-4px;left:-4px;cursor:nesw-resize}
.rp-rh-se{right:2px;bottom:2px;width:24px;height:24px;border-radius:4px;background:var(--color-product);color:var(--color-text-default-on-dark);display:flex;align-items:center;justify-content:center;cursor:nwse-resize;opacity:0}
.rp-tile.rp-ed:focus-visible{outline:2px solid var(--color-focus);outline-offset:2px}
.rp-ed:hover .rp-pbbar,.rp-ed:focus-within .rp-pbbar,.rp-ed.rp-active .rp-pbbar,.react-grid-item:hover .rp-rh-se,.react-grid-item:focus-within .rp-rh-se,.react-grid-item.resizing .rp-rh-se,.react-grid-item.react-draggable-dragging .rp-rh-se{opacity:1}
.rp-ed:hover .rp-thead,.rp-ed:focus-within .rp-thead,.rp-ed.rp-active .rp-thead{opacity:0}
.rp-sizetip{position:absolute;right:32px;bottom:4px;background:var(--color-text-default-on-light);color:var(--color-text-default-on-dark);font-size:12px;border-radius:4px;padding:2px 8px;z-index:2}
.rp-empty{display:flex;flex-direction:column;align-items:center;gap:12px;padding:64px 24px;text-align:center;background:var(--color-paper-background);border-radius:16px}
.rp-empty strong{font-size:16px}
/* missing access */
.rp-bar-actions{flex:none;display:flex;gap:8px;margin-left:auto;padding-left:16px;white-space:nowrap}
.rp-bar-actions button{background:var(--color-paper-background)}
.rp-bar-actions button:hover{background:linear-gradient(var(--color-hover),var(--color-hover)),var(--color-paper-background)}
.rp-issues{margin:0;padding:0;list-style:none;display:flex;flex-direction:column;gap:4px}
.rp-access{display:flex;flex-direction:column;gap:20px;outline:none;font-size:14px;line-height:20px}
.rp-records{min-width:0;height:100%}
.rp-records-note{flex:none;display:flex;flex-direction:column;gap:20px}
.rp-records-list{flex:1 1 auto;display:flex;flex-direction:column;gap:12px;min-width:0;min-height:0}
.rp-records-table{flex:1 1 auto;min-height:240px}
/* Kentico's table writes its own min-width on each cell, which would let columns shrink until they cut their text instead of scrolling sideways. */
.rp-records-table [role="cell"],.rp-records-table [role="columnheader"]{padding:0 10px;min-width:max-content!important}
.rp-records-table [role="cell"]>div{flex:none;max-width:400px}
.rp-records-table [data-column-name^="number-"]{justify-content:flex-end;font-variant-numeric:tabular-nums}
.rp-records-pages{flex:none;padding-bottom:12px;display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:8px 16px;color:var(--color-text-low-emphasis)}
.rp-access p{margin:0;color:var(--color-text-low-emphasis)}
.rp-access h3{margin:0 0 8px;font-size:14px;line-height:20px;font-weight:700;overflow-wrap:anywhere}
.rp-access h4{margin:0 0 8px;font-size:14px;line-height:20px;font-weight:500;overflow-wrap:anywhere}
.rp-access-issue{display:flex;flex-direction:column;gap:16px}
.rp-access-issue h3{margin:0;font-size:16px}
.rp-access-issue+.rp-access-issue{padding-top:20px;border-top:1px solid var(--color-divider-default)}
.rp-access ul{margin:0;padding:0;list-style:none;display:flex;flex-direction:column;gap:8px}
.rp-access li{border-left:3px solid var(--color-warning-background-high-emphasis);padding-left:12px;overflow-wrap:anywhere}
.rp-access b{display:block;font-weight:500}
.rp-access li span{font-size:13px;color:var(--color-text-low-emphasis)}
/* subscriptions */
.rp-subs{overflow-x:auto;background:var(--color-paper-background);border-radius:16px;padding:8px 16px}
.rp-subs .rp-dt{width:100%}
.rp-subs .rp-dt td{height:52px}
.rp-subs-problem{display:block;font-size:13px;color:var(--color-text-low-emphasis)}
.rp-people{margin:0;padding:0;border:0;display:flex;flex-direction:column;gap:8px}
.rp-people legend{padding:0;margin-bottom:8px;font-size:14px;line-height:16px;color:var(--color-text-low-emphasis)}
/* what a tile or a view does with each filter */
.rp-access.rp-rules,.rp-rules{display:flex;flex-direction:column;gap:0}
.rp-link{padding:0;border:0;background:none;color:var(--color-text-default-on-light);font:inherit;text-decoration:underline;cursor:pointer}
.rp-link:disabled{opacity:.5;cursor:default}
.rp-link:focus-visible{outline:2px solid var(--color-focus);outline-offset:2px}
.rp-rule{border-top:1px solid var(--color-divider-default)}
.rp-rule:last-child{border-bottom:1px solid var(--color-divider-default)}
.rp-rule[open]{padding-bottom:20px}
.rp-rule summary{display:flex;align-items:baseline;gap:8px;padding:12px 4px;cursor:pointer;list-style:none;border-radius:4px}
.rp-rule summary::-webkit-details-marker{display:none}
.rp-rule summary::before{content:"";flex:none;width:6px;height:6px;margin-right:4px;border-right:2px solid;border-bottom:2px solid;transform:rotate(-45deg)}
.rp-rule[open] summary::before{transform:translateY(-2px) rotate(45deg)}
.rp-rule summary:hover{background:var(--color-hover)}
.rp-rule summary:focus-visible{outline:2px solid var(--color-focus);outline-offset:-2px}
.rp-rule summary strong{flex:none;max-width:50%;font-weight:500;overflow-wrap:anywhere}
.rp-rule summary span{flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;text-align:right;color:var(--color-text-low-emphasis)}
/* multi-select, in the look of the ones in Kentico's forms */
/* test traffic */
.rp-tt-intro{margin:0;font-size:14px;line-height:20px;max-width:760px}
.rp-tt-effect{margin:0;font-size:16px;line-height:24px;font-weight:700}
.rp-tt{max-width:960px}
[data-add-group]{margin-top:16px}
.rp-tt-word{color:var(--color-text-default-on-light)}
.rp-tt-match{min-width:120px}
.rp-tt-ghead{display:flex;align-items:center;justify-content:space-between;gap:12px}
.rp-tt-ghead h2{margin:0;font-size:16px;line-height:24px;font-weight:700}
.rp-tt-card{display:flex;align-items:flex-start;gap:12px;padding:16px;border-radius:16px;background:var(--color-paper-background);box-shadow:0 0 8px rgba(38,38,38,.08)}
.rp-tt-inputs{flex:1 1 auto;min-width:0;display:flex;flex-wrap:wrap;gap:16px}
.rp-tt-field{flex:1 1 180px}
.rp-tt-operator{flex:1 1 140px}
.rp-tt-values{flex:2 1 260px;min-width:0}
.rp-ms{font-size:14px;line-height:16px}
.rp-ms label{display:block;margin-bottom:8px;color:var(--color-text-low-emphasis)}
.rp-ms-control{min-height:40px;border:1px solid var(--color-input-border);border-radius:20px;background:var(--color-input-background);cursor:pointer}
.rp-ms-control:hover,.rp-ms-focused{border-color:var(--color-border-hover)}
.rp-ms-focused{box-shadow:0 0 0 1px var(--color-border-hover)}
.rp-ms-values{gap:4px;padding:3px 8px 3px 16px}
.rp-ms-values:has(.rp-ms-tag){padding-left:4px}
.rp-ms-tag{max-width:100%;min-width:0}
.rp-ms-none{color:var(--color-text-low-emphasis)}
.rp-ms-buttons{gap:16px;padding-right:16px;font-size:16px}
.rp-ms-menu{margin:4px 0;border-radius:4px;background:var(--color-paper-background);box-shadow:0 0 0 1px rgba(0,0,0,.1),0 4px 11px rgba(0,0,0,.1);overflow:hidden;z-index:2}
.rp-ms-option{display:flex!important;align-items:center;gap:8px;padding:10px 16px 10px 12px;overflow-wrap:anywhere;cursor:pointer}
.rp-ms-active{background:var(--color-background-highlighted, #f4f2ff)}
.rp-ms-chosen{color:var(--color-product);font-weight:500}
.rp-ms-check{flex:none;width:16px;font-size:16px}
.rp-ms-empty{padding:12px 16px;color:var(--color-text-low-emphasis)}
/* the filters of the dashboard */
.rp-manage{position:sticky;bottom:24px;z-index:4;align-self:flex-start;margin-top:auto}
.rp-manage button{position:relative;display:flex;align-items:center;justify-content:center;width:48px;height:48px;padding:0;border:0;border-radius:50%;background:var(--color-product);color:var(--color-text-default-on-dark);box-shadow:0 4px 12px rgba(38,38,38,.3);font:inherit;font-size:20px;cursor:pointer}
.rp-manage button:hover{background-image:linear-gradient(rgba(255,255,255,.16),rgba(255,255,255,.16))}
.rp-manage button:focus-visible{outline:2px solid var(--color-focus);outline-offset:3px}
.rp-manage button:disabled{opacity:.5;cursor:default}
.rp-manage span{position:absolute;top:-4px;right:-4px;min-width:20px;height:20px;padding:0 5px;box-sizing:border-box;border:1px solid var(--color-product);border-radius:10px;background:var(--color-paper-background);color:var(--color-product);font-size:12px;font-weight:700;line-height:18px;text-align:center}
/* the admin has a bar at the bottom of a window this narrow, over the page */
@media (max-width:599px){.rp-manage{bottom:64px}}
.rp-access .rp-managed{gap:0;outline:none}
.rp-access .rp-managed li{display:flex;align-items:flex-start;gap:12px;padding:12px 4px;border-left:0;border-bottom:1px solid var(--color-divider-default);color:var(--color-text-low-emphasis)}
.rp-managed li>div{display:flex;flex-direction:column;gap:8px;flex:1 1 auto;min-width:0}
.rp-managed b{color:var(--color-text-default-on-light)}
.rp-managed .rp-ib{flex:none;width:32px;height:32px}
/* picker */
.rp-pick{display:flex;flex-direction:column;gap:20px}
.rp-pick h3{margin:0 0 12px;font-size:12px;font-weight:400;letter-spacing:.12em;text-transform:uppercase;color:var(--color-text-low-emphasis)}
.rp-cards{display:grid;grid-template-columns:repeat(auto-fill,minmax(220px,1fr));gap:12px}
.rp-card{display:flex;gap:12px;align-items:flex-start;text-align:left;border:1px solid var(--color-paper-border, #dfdfdf);border-radius:8px;background:var(--color-paper-background);padding:14px;cursor:pointer;font:inherit;color:inherit}
.rp-card:hover{background:var(--color-background-highlighted, #f4f2ff)}
.rp-cardic{width:40px;height:40px;border-radius:8px;background:var(--color-background-highlighted, #f4f2ff);color:var(--color-product);display:flex;align-items:center;justify-content:center;flex:none;font-size:20px}
.rp-card b{display:block;font-size:14px;line-height:20px}
.rp-print{position:fixed;inset:0;z-index:10000;overflow:auto;background:#fff;padding:24px;color:var(--color-text-default-on-light)}
.rp-print h1{margin:0 0 4px;font-size:22px;line-height:28px}
.rp-print-note{margin:0 0 16px;font-size:13px;color:var(--color-text-low-emphasis)}
.rp-print-head{list-style:none;margin:0 0 16px;padding:0;display:flex;flex-wrap:wrap;gap:4px 16px;font-size:12px;line-height:16px;color:var(--color-text-low-emphasis)}
.rp-print-tiles{display:flex;flex-wrap:wrap;gap:16px;align-items:flex-start}
.rp-print-tiles>div{break-inside:avoid}
.rp-print .rp-tile{box-shadow:none;border:1px solid var(--color-border-default,#d9d9d9)}
.rp-print .rp-tact,.rp-print .rp-state button{display:none}
.rp-print-tiles>.rp-long{break-inside:auto}
.rp-print .rp-long .rp-tile,.rp-print .rp-long .rp-tbody,.rp-print .rp-long .rp-scroll{height:auto;overflow:visible}
/* Paper has no scroll bar, so a wide table wraps its cells between words, and its tile grows when the words need more room. */
.rp-print .rp-dt th,.rp-print .rp-dt td{white-space:normal;overflow-wrap:break-word}
.rp-print-tiles>.rp-long{min-width:min-content;max-width:100%}.rp-print .rp-long .rp-tile{container-type:normal}
.rp-print .rp-dt td{padding:6px 8px;height:auto}
.rp-print .rp-dt thead{display:table-header-group}
.rp-print .rp-dt tr{break-inside:avoid}
.rp-card .rp-desc{display:block;font-size:12px;line-height:16px;color:var(--color-text-low-emphasis);margin-top:2px}
`;

/** The rules that print only the dashboard's print layout, in landscape. On the page only while that layout is, so the browser's own print of the page is unchanged. */
export const PRINT_STYLES = `
@media print{
body *:not(.rp-print):not(.rp-print *):not(:has(.rp-print)){display:none!important}
html,body,:has(.rp-print){height:auto!important;min-height:0!important;overflow:visible!important;background:#fff!important}
.rp-print{position:static;overflow:visible;padding:0}
.rp-print-note{display:none}
.rp-print *{-webkit-print-color-adjust:exact;print-color-adjust:exact}
}
@page{size:landscape;margin:10mm}
`;
