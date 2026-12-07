// Lets the tree header act as a drop zone for "move to the top level".
// FsTree only accepts drops on items, so dragging an item back to the root needs this.
// The tree keeps doing the drag itself; this module only watches which nested item is dragged.
export function init(zone, treeHost, dotnet) {
    let dragId = null;

    const clear = () => {
        dragId = null;
        zone.classList.remove("drop-active");
    };

    const start = event => {
        // The tree cancels drags it does not allow (it handles the event before it bubbles up here)
        const item = event.target.closest?.("[data-fs-tree-id]");
        const nested = item && treeHost.contains(item) && item.parentElement.closest("[data-fs-tree-id]");
        dragId = !event.defaultPrevented && nested ? item.dataset.fsTreeId : null;
    };

    const over = event => {
        if (!dragId) return;
        event.preventDefault();
        event.dataTransfer.dropEffect = "move";
        zone.classList.add("drop-active");
    };

    const leave = event => {
        if (!(event.relatedTarget instanceof Node && zone.contains(event.relatedTarget))) zone.classList.remove("drop-active");
    };

    const drop = async event => {
        if (!dragId) return;
        event.preventDefault();
        const id = dragId;
        clear();
        await dotnet.invokeMethodAsync("DropOnRootAsync", id);
    };

    treeHost.addEventListener("dragstart", start);
    treeHost.addEventListener("dragend", clear);
    zone.addEventListener("dragover", over);
    zone.addEventListener("dragleave", leave);
    zone.addEventListener("drop", drop);

    return {
        dispose() {
            treeHost.removeEventListener("dragstart", start);
            treeHost.removeEventListener("dragend", clear);
            zone.removeEventListener("dragover", over);
            zone.removeEventListener("dragleave", leave);
            zone.removeEventListener("drop", drop);
        }
    };
}
