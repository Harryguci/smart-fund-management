from app.services.retrieval_utils import cosine_distance_to_similarity, filter_and_dedupe_chunks


class _Chunk:
    def __init__(self, chunk_id: str, content: str):
        self.id = chunk_id
        self.content = content


class _Doc:
    def __init__(self, doc_id: str, title: str = "Doc"):
        self.id = doc_id
        self.title = title


def test_cosine_distance_to_similarity():
    assert cosine_distance_to_similarity(0.2) == 0.8


def test_filter_and_dedupe_chunks_respects_distance_and_per_document_cap():
    results = [
        (_Chunk("c1", "a"), _Doc("d1"), 0.2),
        (_Chunk("c2", "b"), _Doc("d1"), 0.25),
        (_Chunk("c3", "c"), _Doc("d2"), 0.3),
        (_Chunk("c4", "d"), _Doc("d2"), 0.9),
    ]
    filtered = filter_and_dedupe_chunks(
        results,
        max_distance=0.4,
        top_k=3,
        max_per_document=1,
    )
    assert len(filtered) == 2
    assert filtered[0][0].id == "c1"
    assert filtered[1][0].id == "c3"
